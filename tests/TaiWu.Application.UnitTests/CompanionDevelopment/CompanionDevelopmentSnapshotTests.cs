using NSubstitute;
using TaiWu.Application.CompanionCandidates;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Domain.CompanionCandidates;
using Xunit;

namespace TaiWu.Application.UnitTests.CompanionDevelopment;

public sealed class CompanionDevelopmentSnapshotTests
{
    [Fact]
    public void Build_reuses_one_selected_profile_and_projects_authorized_facts()
    {
        var martial = new CandidateProfileFieldIdentity(
            CandidateProfileField.BaseMartialQualification,
            new CandidateDisciplineIdentity(
                CandidateDisciplineDomain.Martial,
                0));
        var live = new CandidateProfileFieldIdentity(
            CandidateProfileField.CurrentMartialQualification,
            new CandidateDisciplineIdentity(
                CandidateDisciplineDomain.Martial,
                0));
        var conflict = new CandidateProfileFieldIdentity(
            CandidateProfileField.BaseLifeSkillQualification,
            new CandidateDisciplineIdentity(
                CandidateDisciplineDomain.LifeSkill,
                0));
        var martialFact = Confirmed(martial, CandidateFactValue.Int16(72));
        var liveFact = CandidateProfileFact.Unsupported(
            live,
            new CandidateUnavailableReason(
                "LIVE_RUNTIME_UNAVAILABLE",
                "The live-modified value is unavailable."),
            []);
        var conflictFact = Conflicting(conflict);
        var profile = Profile(
            9,
            [
                Confirmed(
                    new CandidateProfileFieldIdentity(
                        CandidateProfileField.RosterMembership),
                    CandidateFactValue.Boolean(true)),
                Confirmed(
                    new CandidateProfileFieldIdentity(
                        CandidateProfileField.VillageWorkCandidateMembership),
                    CandidateFactValue.Boolean(false)),
                martialFact,
                liveFact,
                conflictFact
            ]);
        var unrelated = Profile(2, []);
        var display = new CompanionCandidateDisplay(
            profile.Identity,
            "範例同道",
            "Synthetic Companion",
            null,
            null);
        var source = Snapshot(
            [profile, unrelated],
            displays: [display],
            omissions:
            [
                new CompanionCandidateOmission(
                    profile.Identity.CharacterId,
                    "SELECTED_DETAIL_MISSING",
                    "One selected detail is missing."),
                new CompanionCandidateOmission(
                    unrelated.Identity.CharacterId,
                    "OTHER_DETAIL_MISSING",
                    "Another detail is missing.")
            ],
            diagnostics:
            [
                new CompanionCandidateSnapshotDiagnostic(
                    "SELECTED_WARNING",
                    CompanionCandidateSnapshotDiagnosticSeverity.Warning,
                    "The selected companion needs review.",
                    profile.Identity),
                new CompanionCandidateSnapshotDiagnostic(
                    "OTHER_WARNING",
                    CompanionCandidateSnapshotDiagnosticSeverity.Warning,
                    "Another companion needs review.",
                    unrelated.Identity)
            ]);

        var result = new BuildCompanionDevelopmentSnapshot().Execute(
            CompanionCandidateSnapshotReadResult.Complete(source),
            new CompanionDevelopmentSnapshotRequest(profile.Identity),
            TestContext.Current.CancellationToken);

        Assert.Equal(CompanionDevelopmentSnapshotReadStatus.Complete, result.Status);
        var snapshot = Assert.IsType<CompanionDevelopmentSnapshot>(result.Snapshot);
        Assert.Same(profile, snapshot.SelectedProfile);
        Assert.Equal(profile.SourceVersions, snapshot.SourceVersions);
        Assert.Equal(Sha, snapshot.SourceFingerprint);
        Assert.Same(display, snapshot.Display);
        Assert.Equal(5, snapshot.CandidateSourceFacts.Length);
        Assert.Equal(103, snapshot.CurrentFacts.Length);
        Assert.Same(martialFact, snapshot.FindCurrentFact(martial)!.SourceFact);
        Assert.Equal(
            CompanionDevelopmentFactSourceKind.SavedBase,
            snapshot.FindCurrentFact(martial)!.SourceKind);
        Assert.Same(liveFact, snapshot.FindCurrentFact(live)!.SourceFact);
        Assert.Equal(
            CompanionDevelopmentFactSourceKind.LiveModified,
            snapshot.FindCurrentFact(live)!.SourceKind);
        Assert.Same(conflictFact, snapshot.FindCurrentFact(conflict)!.SourceFact);
        Assert.True(snapshot.FindCurrentFact(conflict)!.IsConflicting);
        var missingAge = Assert.IsType<CompanionDevelopmentProfileFact>(
            snapshot.FindCurrentFact(new CandidateProfileFieldIdentity(
                CandidateProfileField.CurrentAge)));
        Assert.True(missingAge.IsMissing);
        Assert.Null(missingAge.EvidenceState);
        Assert.Single(snapshot.Omissions);
        Assert.Equal("SELECTED_DETAIL_MISSING", snapshot.Omissions[0].ReasonIdentity);
        Assert.Single(snapshot.Diagnostics);
        Assert.Equal("SELECTED_WARNING", snapshot.Diagnostics[0].Identity);
        Assert.Equal(64, snapshot.Fingerprint.Length);
    }

    [Fact]
    public void Projection_is_canonical_immutable_and_excludes_display_from_identity()
    {
        var profile = Profile(9, []);
        var warning = new CompanionCandidateSnapshotWarning(
            CompanionCandidateSnapshotWarningKind.ArchiveLoadWarning,
            "First safe message.");
        var firstSource = Snapshot(
            [Profile(2, []), profile],
            capturedAt: DateTimeOffset.Parse("2026-08-25T10:00:00Z"),
            displays:
            [
                new CompanionCandidateDisplay(
                    profile.Identity,
                    "甲",
                    "First label",
                    null,
                    null)
            ],
            warnings: [warning]);
        var secondSource = Snapshot(
            [profile, Profile(2, [])],
            capturedAt: DateTimeOffset.Parse("2026-08-25T11:00:00Z"),
            displays:
            [
                new CompanionCandidateDisplay(
                    profile.Identity,
                    "乙",
                    "Second label",
                    null,
                    null)
            ],
            warnings:
            [
                new CompanionCandidateSnapshotWarning(
                    CompanionCandidateSnapshotWarningKind.ArchiveLoadWarning,
                    "A different safe message.")
            ]);
        var builder = new BuildCompanionDevelopmentSnapshot();
        var request = new CompanionDevelopmentSnapshotRequest(profile.Identity);

        var first = builder.Execute(
            CompanionCandidateSnapshotReadResult.Complete(firstSource),
            request,
            TestContext.Current.CancellationToken).Snapshot!;
        var second = builder.Execute(
            CompanionCandidateSnapshotReadResult.Complete(secondSource),
            request,
            TestContext.Current.CancellationToken).Snapshot!;

        Assert.Equal(first.Fingerprint, second.Fingerprint);
        Assert.NotEqual(first.CapturedAtUtc, second.CapturedAtUtc);
        Assert.NotEqual(first.Display!.EnglishName, second.Display!.EnglishName);
        Assert.Equal(
            first.CurrentFacts.Select(FactKey),
            second.CurrentFacts.Select(FactKey));
        Assert.DoesNotContain(
            typeof(CompanionDevelopmentSnapshot).GetProperties(),
            property => property.CanWrite);
        Assert.DoesNotContain(
            typeof(CompanionDevelopmentProfileFact).GetProperties(),
            property => property.CanWrite);
    }

    [Fact]
    public void Build_preserves_partial_missing_not_found_and_profile_bound_states()
    {
        var profile = Profile(9, []);
        var source = Snapshot([profile]);
        var builder = new BuildCompanionDevelopmentSnapshot();

        var partial = builder.Execute(
            CompanionCandidateSnapshotReadResult.Partial(source),
            new CompanionDevelopmentSnapshotRequest(profile.Identity),
            TestContext.Current.CancellationToken);
        var missing = builder.Execute(
            CompanionCandidateSnapshotReadResult.Complete(source),
            new CompanionDevelopmentSnapshotRequest(new CandidateIdentity(10)),
            TestContext.Current.CancellationToken);
        var bounded = builder.Execute(
            CompanionCandidateSnapshotReadResult.Complete(Snapshot(
                Enumerable.Range(
                        1,
                        CompanionDevelopmentSnapshotRequest.ProfileScanLimit + 1)
                    .Select(id => Profile(id, [])))),
            new CompanionDevelopmentSnapshotRequest(new CandidateIdentity(1)),
            TestContext.Current.CancellationToken);

        Assert.Equal(CompanionDevelopmentSnapshotReadStatus.Partial, partial.Status);
        Assert.NotNull(partial.Snapshot);
        Assert.Equal(
            CompanionDevelopmentSnapshotReadStatus.CandidateNotFound,
            missing.Status);
        Assert.Null(missing.Snapshot);
        Assert.Equal(
            CompanionDevelopmentSnapshotReadStatus.ProfileLimitExceeded,
            bounded.Status);
        Assert.Null(bounded.Snapshot);
    }

    [Theory]
    [InlineData(
        CompanionCandidateSnapshotReadStatus.SaveUnavailable,
        CompanionDevelopmentSnapshotReadStatus.SaveUnavailable)]
    [InlineData(
        CompanionCandidateSnapshotReadStatus.UnsupportedVersion,
        CompanionDevelopmentSnapshotReadStatus.UnsupportedVersion)]
    [InlineData(
        CompanionCandidateSnapshotReadStatus.ChangedRevision,
        CompanionDevelopmentSnapshotReadStatus.ChangedRevision)]
    [InlineData(
        CompanionCandidateSnapshotReadStatus.ReadFailed,
        CompanionDevelopmentSnapshotReadStatus.ReadFailed)]
    public void Build_discards_failed_or_changed_source_reads(
        CompanionCandidateSnapshotReadStatus sourceStatus,
        CompanionDevelopmentSnapshotReadStatus expected)
    {
        var read = CompanionCandidateSnapshotReadResult.Failed(
            sourceStatus,
            "SOURCE_FAILED",
            "The source read failed safely.");

        var result = new BuildCompanionDevelopmentSnapshot().Execute(
            read,
            new CompanionDevelopmentSnapshotRequest(new CandidateIdentity(9)),
            TestContext.Current.CancellationToken);

        Assert.Equal(expected, result.Status);
        Assert.Equal(sourceStatus, result.SourceReadStatus);
        Assert.Null(result.Snapshot);
        Assert.NotNull(result.FailureIdentity);
    }

    [Fact]
    public async Task Read_uses_one_snapshot_call_and_supports_reuse_without_a_read()
    {
        var profile = Profile(9, []);
        var sourceRead = CompanionCandidateSnapshotReadResult.Complete(
            Snapshot([profile]));
        var reader = Substitute.For<ICompanionCandidateSnapshotReader>();
        reader.ReadAsync(
                CompanionCandidateSnapshotReadRequest.Current,
                Arg.Any<CancellationToken>())
            .Returns(sourceRead);
        var request = new CompanionDevelopmentSnapshotRequest(profile.Identity);

        var read = await new ReadCompanionDevelopmentSnapshot(reader)
            .ExecuteAsync(request, TestContext.Current.CancellationToken);
        var reused = new BuildCompanionDevelopmentSnapshot().Execute(
            sourceRead,
            request,
            TestContext.Current.CancellationToken);

        Assert.Equal(read.Snapshot!.Fingerprint, reused.Snapshot!.Fingerprint);
        await reader.Received(1).ReadAsync(
            CompanionCandidateSnapshotReadRequest.Current,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancellation_stops_before_and_immediately_after_source_read()
    {
        var reader = Substitute.For<ICompanionCandidateSnapshotReader>();
        using var before = new CancellationTokenSource();
        before.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new ReadCompanionDevelopmentSnapshot(reader).ExecuteAsync(
                new CompanionDevelopmentSnapshotRequest(new CandidateIdentity(9)),
                before.Token));
        await reader.DidNotReceive().ReadAsync(
            Arg.Any<CompanionCandidateSnapshotReadRequest>(),
            Arg.Any<CancellationToken>());

        using var after = new CancellationTokenSource();
        var profile = Profile(9, []);
        reader.ReadAsync(
                CompanionCandidateSnapshotReadRequest.Current,
                after.Token)
            .Returns(_ =>
            {
                after.Cancel();
                return CompanionCandidateSnapshotReadResult.Complete(
                    Snapshot([profile]));
            });

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new ReadCompanionDevelopmentSnapshot(reader).ExecuteAsync(
                new CompanionDevelopmentSnapshotRequest(profile.Identity),
                after.Token));
    }

    [Fact]
    public void Contracts_reject_invalid_result_states_and_path_like_failure_ids()
    {
        var profile = Profile(9, []);
        var snapshot = new BuildCompanionDevelopmentSnapshot().Execute(
            CompanionCandidateSnapshotReadResult.Complete(Snapshot([profile])),
            new CompanionDevelopmentSnapshotRequest(profile.Identity),
            TestContext.Current.CancellationToken).Snapshot!;

        Assert.Throws<ArgumentException>(() =>
            CompanionDevelopmentSnapshotReadResult.Complete(
                snapshot,
                CompanionCandidateSnapshotReadStatus.ChangedRevision));
        Assert.Throws<ArgumentException>(() =>
            CompanionDevelopmentSnapshotReadResult.Failed(
                CompanionDevelopmentSnapshotReadStatus.Complete,
                CompanionCandidateSnapshotReadStatus.Complete,
                "INVALID",
                "Invalid state."));
        Assert.Throws<ArgumentException>(() =>
            CompanionDevelopmentSnapshotReadResult.Failed(
                CompanionDevelopmentSnapshotReadStatus.ReadFailed,
                CompanionCandidateSnapshotReadStatus.ReadFailed,
                @"C:\local\save.sav",
                "Unsafe identity."));
    }

    private const string Sha =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    private static CompanionCandidateSnapshot Snapshot(
        IEnumerable<CandidateProfile> profiles,
        DateTimeOffset? capturedAt = null,
        IEnumerable<CompanionCandidateOmission>? omissions = null,
        IEnumerable<CompanionCandidateSnapshotWarning>? warnings = null,
        IEnumerable<CompanionCandidateSnapshotDiagnostic>? diagnostics = null,
        IEnumerable<CompanionCandidateDisplay>? displays = null) => new(
        capturedAt ?? DateTimeOffset.Parse("2026-08-25T10:00:00Z"),
        Versions(),
        profiles,
        omissions ?? [],
        warnings ?? [],
        diagnostics ?? [],
        displays ?? []);

    private static CandidateProfile Profile(
        int characterId,
        IEnumerable<CandidateProfileFact> facts) => new(
        new CandidateIdentity(characterId),
        CandidateUniverseState.Eligible,
        Versions(),
        facts,
        []);

    private static CandidateProfileSourceVersions Versions() => new(
        Sha,
        "1.0.0+3918df411fc7c67fdc7f0094ca8619eacfe9da20",
        "3",
        "1",
        "3");

    private static CandidateProfileFact Confirmed(
        CandidateProfileFieldIdentity identity,
        CandidateFactValue value)
    {
        var provenance = Provenance("CONFIGURED_SAVE");
        return CandidateProfileFact.Confirmed(
            identity,
            value,
            provenance,
            [new CandidateEvidenceReference("SYNTHETIC_FACT", provenance)]);
    }

    private static CandidateProfileFact Conflicting(
        CandidateProfileFieldIdentity identity)
    {
        var first = Provenance("FIRST_SOURCE");
        var second = Provenance("SECOND_SOURCE");
        return CandidateProfileFact.Conflicting(
            identity,
            [
                new CandidateConflictValue(
                    CandidateFactValue.Int16(40),
                    first,
                    [new CandidateEvidenceReference("FIRST_FACT", first)]),
                new CandidateConflictValue(
                    CandidateFactValue.Int16(60),
                    second,
                    [new CandidateEvidenceReference("SECOND_FACT", second)])
            ],
            new CandidateConflictDecision(
                CandidateConflictDecisionKind.Unresolved,
                "NO_PRECEDENCE"),
            []);
    }

    private static CandidateFactProvenance Provenance(string identity) => new(
        CandidateEvidenceSourceKind.ConfiguredSave,
        identity,
        "1",
        Sha);

    private static string FactKey(CompanionDevelopmentProfileFact fact) =>
        $"{fact.Identity.Field}|{fact.Identity.Discipline?.Domain}|"
        + $"{fact.Identity.Discipline?.Type}|{fact.Identity.MainAttribute}";
}
