using NSubstitute;
using TaiWu.Application.CompanionCandidates;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Application.UnitTests.CompanionDevelopment;

public sealed class PlanCompanionDevelopmentTests
{
    [Fact]
    public async Task Execute_reads_once_and_builds_one_coherent_gap_plan()
    {
        var read = SnapshotRead(Confirmed(40));
        var reader = Reader(read);
        var request = Request();

        var result = await new PlanCompanionDevelopment(reader).ExecuteAsync(
            request,
            TestContext.Current.CancellationToken);

        Assert.Equal(CompanionDevelopmentPlanningStatus.Complete, result.Status);
        Assert.Equal(
            CompanionDevelopmentPlanOutcome.GapReported,
            result.Plan!.Outcome);
        Assert.Equal(
            request.SelectedCharacter,
            result.Plan.Baseline.SelectedCharacter);
        Assert.Equal(
            result.Plan.Baseline.SourceVersions,
            result.Plan.Registry.ResolvedSourceVersions);
        Assert.Equal(
            result.Plan.Baseline.Fingerprint,
            result.Plan.GapAnalysis.Baseline.Fingerprint);
        Assert.Empty(result.Plan.Registry.Opportunities);
        Assert.Empty(result.Plan.Phases);
        Assert.Empty(result.Plan.Alternatives);
        Assert.Equal(1, result.WorkCounts.SnapshotReads);
        Assert.Equal(0, result.WorkCounts.SnapshotReuses);
        Assert.Equal(1, result.WorkCounts.ObjectiveResolutions);
        Assert.Equal(1, result.WorkCounts.RegistryResolutions);
        Assert.Equal(1, result.WorkCounts.BaselineConstructions);
        Assert.Equal(1, result.WorkCounts.GapEvaluations);
        Assert.Equal(0, result.WorkCounts.OpportunityEvaluations);
        Assert.Equal(1, result.WorkCounts.Searches);
        Assert.Equal(0, result.WorkCounts.Selections);
        Assert.Contains(
            result.Diagnostics,
            item => item.Identity
                == "DEVELOPMENT_GAP_DOES_NOT_PROVE_REACHABILITY");
        await reader.Received(1).ExecuteAsync(
            Arg.Is<CompanionDevelopmentSnapshotRequest>(item =>
                item != null
                && item.SelectedCharacter == request.SelectedCharacter),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reuse_performs_no_read_and_does_not_change_semantic_result()
    {
        var read = SnapshotRead(Confirmed(40));
        var reader = Reader(read);
        var workflow = new PlanCompanionDevelopment(reader);
        var request = Request();

        var sourced = await workflow.ExecuteAsync(
            request,
            TestContext.Current.CancellationToken);
        var reused = workflow.ExecuteFromSnapshot(
            request,
            read,
            TestContext.Current.CancellationToken);

        Assert.Equal(1, sourced.WorkCounts.SnapshotReads);
        Assert.Equal(1, reused.WorkCounts.SnapshotReuses);
        Assert.Equal(0, reused.WorkCounts.SnapshotReads);
        Assert.Equal(sourced.Plan!.Fingerprint, reused.Plan!.Fingerprint);
        Assert.Equal(sourced.Fingerprint, reused.Fingerprint);
        await reader.Received(1).ExecuteAsync(
            Arg.Any<CompanionDevelopmentSnapshotRequest>(),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(
        CompanionDevelopmentSnapshotReadStatus.CandidateNotFound,
        CompanionCandidateSnapshotReadStatus.Complete,
        CompanionDevelopmentPlanningStatus.CandidateNotFound)]
    [InlineData(
        CompanionDevelopmentSnapshotReadStatus.ProfileLimitExceeded,
        CompanionCandidateSnapshotReadStatus.Complete,
        CompanionDevelopmentPlanningStatus.ProfileLimitExceeded)]
    [InlineData(
        CompanionDevelopmentSnapshotReadStatus.SaveUnavailable,
        CompanionCandidateSnapshotReadStatus.SaveUnavailable,
        CompanionDevelopmentPlanningStatus.SaveUnavailable)]
    [InlineData(
        CompanionDevelopmentSnapshotReadStatus.UnsupportedVersion,
        CompanionCandidateSnapshotReadStatus.UnsupportedVersion,
        CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion)]
    [InlineData(
        CompanionDevelopmentSnapshotReadStatus.ChangedRevision,
        CompanionCandidateSnapshotReadStatus.ChangedRevision,
        CompanionDevelopmentPlanningStatus.ChangedRevision)]
    [InlineData(
        CompanionDevelopmentSnapshotReadStatus.ReadFailed,
        CompanionCandidateSnapshotReadStatus.ReadFailed,
        CompanionDevelopmentPlanningStatus.SourceFailure)]
    public void Snapshot_failures_remain_typed(
        CompanionDevelopmentSnapshotReadStatus snapshotStatus,
        CompanionCandidateSnapshotReadStatus sourceStatus,
        CompanionDevelopmentPlanningStatus expected)
    {
        var read = CompanionDevelopmentSnapshotReadResult.Failed(
            snapshotStatus,
            sourceStatus,
            "SYNTHETIC_SNAPSHOT_FAILURE",
            "Synthetic safe failure.");

        var result = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                Request(),
                read,
                TestContext.Current.CancellationToken);

        Assert.Equal(expected, result.Status);
        Assert.Equal(snapshotStatus, result.SnapshotReadStatus);
        Assert.Null(result.Plan);
        Assert.Equal("SYNTHETIC_SNAPSHOT_FAILURE", result.FailureIdentity);
        Assert.Equal(1, result.WorkCounts.SnapshotReuses);
    }

    [Fact]
    public async Task Invalid_candidate_source_is_typed_before_any_read()
    {
        var reader = Substitute.For<IReadCompanionDevelopmentSnapshot>();
        var request = Request(candidateSourceRuleIdentity: "FOREIGN_SOURCE");

        var result = await new PlanCompanionDevelopment(reader).ExecuteAsync(
            request,
            TestContext.Current.CancellationToken);

        Assert.Equal(
            CompanionDevelopmentPlanningStatus.InvalidRequest,
            result.Status);
        Assert.Equal(0, result.WorkCounts.SnapshotReads);
        await reader.DidNotReceive().ExecuteAsync(
            Arg.Any<CompanionDevelopmentSnapshotRequest>(),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("FOREIGN_OBJECTIVE", "1", CandidateDisciplineDomain.Martial, (short)0)]
    [InlineData("MARTIAL_BASE_APTITUDE_TARGET", "0", CandidateDisciplineDomain.Martial, (short)0)]
    [InlineData("MARTIAL_BASE_APTITUDE_TARGET", "1", CandidateDisciplineDomain.LifeSkill, (short)0)]
    [InlineData("MARTIAL_BASE_APTITUDE_TARGET", "1", CandidateDisciplineDomain.Martial, (short)14)]
    public void Unsupported_objectives_resolve_only_after_snapshot_version_is_known(
        string identity,
        string version,
        CandidateDisciplineDomain domain,
        short type)
    {
        var selection = new CompanionDevelopmentObjectiveSelection(
            new CompanionDevelopmentObjectiveIdentity(identity),
            version,
            new CandidateDisciplineIdentity(domain, type),
            50);
        var request = Request(objective: selection);

        var result = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                request,
                SnapshotRead(Confirmed(40)),
                TestContext.Current.CancellationToken);

        Assert.Equal(
            CompanionDevelopmentPlanningStatus.UnsupportedObjective,
            result.Status);
        Assert.Equal(1, result.WorkCounts.ObjectiveResolutions);
        Assert.Equal(0, result.WorkCounts.RegistryResolutions);
        Assert.Null(result.Plan);
    }

    [Fact]
    public void Unsupported_source_and_stale_registry_are_distinct()
    {
        var unsupportedSource = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                Request(),
                SnapshotRead(
                    Confirmed(40, saveSha256: Sha),
                    Versions(gameDataVersion: "UNSUPPORTED_VERSION")),
                TestContext.Current.CancellationToken);
        var staleRegistry = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                Request(registryVersion: "0"),
                SnapshotRead(Confirmed(40)),
                TestContext.Current.CancellationToken);

        Assert.Equal(
            CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion,
            unsupportedSource.Status);
        Assert.Equal(0, unsupportedSource.WorkCounts.RegistryResolutions);
        Assert.Equal(
            CompanionDevelopmentPlanningStatus.StaleRegistry,
            staleRegistry.Status);
        Assert.Equal(1, staleRegistry.WorkCounts.RegistryResolutions);
    }

    [Theory]
    [InlineData("INCOMPLETE", CompanionDevelopmentPlanningStatus.EvidenceIncomplete, CompanionDevelopmentPlanOutcome.EvidenceIncomplete)]
    [InlineData("STALE", CompanionDevelopmentPlanningStatus.StaleEvidence, CompanionDevelopmentPlanOutcome.Stale)]
    [InlineData("CONFLICTING", CompanionDevelopmentPlanningStatus.Conflict, CompanionDevelopmentPlanOutcome.Conflict)]
    public void Current_evidence_states_survive_orchestration(
        string state,
        CompanionDevelopmentPlanningStatus expectedStatus,
        CompanionDevelopmentPlanOutcome expectedPlan)
    {
        var fact = state switch
        {
            "INCOMPLETE" => CandidateProfileFact.Incomplete(
                Capability(),
                new CandidateUnavailableReason(
                    "CURRENT_INCOMPLETE",
                    "Synthetic incomplete fact."),
                []),
            "STALE" => CandidateProfileFact.Stale(
                Capability(),
                CandidateFactValue.Int16(40),
                Provenance("CONFIGURED_SAVE"),
                new CandidateUnavailableReason(
                    "CURRENT_STALE",
                    "Synthetic stale fact."),
                []),
            "CONFLICTING" => Conflicting(),
            _ => throw new InvalidOperationException()
        };

        var result = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                Request(),
                SnapshotRead(fact),
                TestContext.Current.CancellationToken);

        Assert.Equal(expectedStatus, result.Status);
        Assert.Equal(expectedPlan, result.Plan!.Outcome);
        Assert.Empty(result.Plan.Phases);
    }

    [Fact]
    public void Bounded_planning_is_typed_with_authoritative_plan_intact()
    {
        var workflow = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>(),
            new BuildCompanionDevelopmentBaseline(),
            new AdvancingTimeProvider(TimeSpan.FromSeconds(3)));

        var result = workflow.ExecuteFromSnapshot(
            Request(),
            SnapshotRead(Confirmed(40)),
            TestContext.Current.CancellationToken);

        Assert.Equal(CompanionDevelopmentPlanningStatus.Bounded, result.Status);
        Assert.Equal(
            CompanionDevelopmentPlanOutcome.Bounded,
            result.Plan!.Outcome);
        Assert.Equal(
            [CompanionDevelopmentPlanBoundKind.Elapsed],
            result.Plan.Coverage.ReachedBounds);
        Assert.Empty(result.Plan.Phases);
    }

    [Fact]
    public async Task Cancellation_is_typed_before_and_after_snapshot_call()
    {
        var reader = Substitute.For<IReadCompanionDevelopmentSnapshot>();
        using var before = new CancellationTokenSource();
        before.Cancel();
        var workflow = new PlanCompanionDevelopment(reader);

        var beforeResult = await workflow.ExecuteAsync(Request(), before.Token);

        Assert.Equal(
            CompanionDevelopmentPlanningStatus.Cancelled,
            beforeResult.Status);
        Assert.Equal(0, beforeResult.WorkCounts.SnapshotReads);
        await reader.DidNotReceive().ExecuteAsync(
            Arg.Any<CompanionDevelopmentSnapshotRequest>(),
            Arg.Any<CancellationToken>());

        using var after = new CancellationTokenSource();
        reader.ExecuteAsync(
                Arg.Any<CompanionDevelopmentSnapshotRequest>(),
                after.Token)
            .Returns(_ =>
            {
                after.Cancel();
                return Task.FromCanceled<CompanionDevelopmentSnapshotReadResult>(
                    after.Token);
            });

        var afterResult = await workflow.ExecuteAsync(Request(), after.Token);

        Assert.Equal(
            CompanionDevelopmentPlanningStatus.Cancelled,
            afterResult.Status);
        Assert.Equal(1, afterResult.WorkCounts.SnapshotReads);
    }

    [Fact]
    public void Optional_comparison_remains_objective_local_and_coherent()
    {
        var comparison = CompanionDevelopmentObjectiveSelection
            .MartialBaseAptitude(Martial(0), 60);
        var request = Request(comparisonObjective: comparison);

        var result = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                request,
                SnapshotRead(Confirmed(40)),
                TestContext.Current.CancellationToken);

        Assert.Equal(CompanionDevelopmentPlanningStatus.Complete, result.Status);
        Assert.NotNull(result.Plan!.ObjectiveComparison);
        Assert.Equal(
            CompanionDevelopmentObjectiveComparisonOutcome.Compatible,
            result.Plan.ObjectiveComparison.Outcome);
        Assert.Equal(2, result.WorkCounts.ObjectiveResolutions);
        Assert.Empty(result.Plan.Phases);
    }

    [Fact]
    public void Partial_snapshot_diagnostic_cannot_replace_authoritative_result()
    {
        var result = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                Request(),
                SnapshotRead(
                    Confirmed(40),
                    sourceStatus: CompanionCandidateSnapshotReadStatus.Partial),
                TestContext.Current.CancellationToken);

        Assert.Equal(CompanionDevelopmentPlanningStatus.Complete, result.Status);
        Assert.Equal(
            CompanionDevelopmentPlanOutcome.GapReported,
            result.Plan!.Outcome);
        Assert.Contains(
            result.Diagnostics,
            item => item.Identity == "DEVELOPMENT_SNAPSHOT_PARTIAL");
    }

    [Fact]
    public void Baseline_copies_only_the_target_fact_by_reference()
    {
        var fact = Confirmed(40);
        var read = SnapshotRead(fact, additionalFacts:
        [
            Confirmed(
                72,
                new CandidateProfileFieldIdentity(CandidateProfileField.CurrentAge))
        ]);
        var snapshot = read.Snapshot!;
        var objective = VerifiedCompanionDevelopmentObjectives
            .CreateMartialBaseAptitudeTarget(Martial(0), 50);

        var baseline = new BuildCompanionDevelopmentBaseline().Execute(
            snapshot,
            objective,
            TestContext.Current.CancellationToken);

        var baselineFact = Assert.Single(baseline.Facts);
        Assert.Same(fact, baselineFact.SourceFact);
        Assert.Equal(Capability(), baselineFact.Capability);
    }

    [Fact]
    public void Request_and_result_are_path_free_immutable_and_repeatable()
    {
        var request = Request();
        var read = SnapshotRead(Confirmed(40));
        var workflow = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>());

        var first = workflow.ExecuteFromSnapshot(
            request,
            read,
            TestContext.Current.CancellationToken);
        var second = workflow.ExecuteFromSnapshot(
            request,
            read,
            TestContext.Current.CancellationToken);

        Assert.Equal(first.Fingerprint, second.Fingerprint);
        Assert.Equal(first.Plan!.Fingerprint, second.Plan!.Fingerprint);
        Assert.DoesNotContain(
            typeof(CompanionDevelopmentPlanningResult).GetProperties(),
            property => property.CanWrite
                || property.Name.Contains("Path", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Raw", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Exception", StringComparison.OrdinalIgnoreCase));
        Assert.Throws<ArgumentException>(() => Request(
            candidateSourceRuleIdentity: @"C:\local\source"));
    }

    private const string Sha =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    private static CompanionDevelopmentPlanningRequest Request(
        CompanionDevelopmentObjectiveSelection? objective = null,
        string candidateSourceRuleIdentity =
            CompanionDevelopmentSnapshot.CandidateSourceRuleIdentity,
        string registryVersion =
            VerifiedCompanionDevelopmentOpportunityRegistry.SemanticVersion,
        CompanionDevelopmentObjectiveSelection? comparisonObjective = null) => new(
        new CandidateIdentity(9),
        candidateSourceRuleIdentity,
        CompanionDevelopmentSnapshot.CandidateSourceRuleVersion,
        objective ?? CompanionDevelopmentObjectiveSelection.MartialBaseAptitude(
            Martial(0),
            50),
        new CompanionDevelopmentOpportunityRegistryIdentity(
            VerifiedCompanionDevelopmentOpportunityRegistry.Identity),
        registryVersion,
        CompanionDevelopmentPlanBounds.GapOnly(),
        comparisonObjective);

    private static IReadCompanionDevelopmentSnapshot Reader(
        CompanionDevelopmentSnapshotReadResult result)
    {
        var reader = Substitute.For<IReadCompanionDevelopmentSnapshot>();
        reader.ExecuteAsync(
                Arg.Any<CompanionDevelopmentSnapshotRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(result);
        return reader;
    }

    private static CompanionDevelopmentSnapshotReadResult SnapshotRead(
        CandidateProfileFact? targetFact,
        CandidateProfileSourceVersions? versions = null,
        CompanionCandidateSnapshotReadStatus sourceStatus =
            CompanionCandidateSnapshotReadStatus.Complete,
        IEnumerable<CandidateProfileFact>? additionalFacts = null)
    {
        var sourceVersions = versions ?? Versions();
        var facts = additionalFacts?.ToList() ?? [];
        if (targetFact is not null)
        {
            facts.Add(targetFact);
        }

        var profile = new CandidateProfile(
            new CandidateIdentity(9),
            CandidateUniverseState.Eligible,
            sourceVersions,
            facts,
            []);
        var source = new CompanionCandidateSnapshot(
            DateTimeOffset.Parse("2026-08-25T10:00:00Z"),
            sourceVersions,
            [profile],
            omissions: [],
            warnings: [],
            diagnostics: [],
            displays: []);
        var candidateRead = sourceStatus
            == CompanionCandidateSnapshotReadStatus.Partial
                ? CompanionCandidateSnapshotReadResult.Partial(source)
                : CompanionCandidateSnapshotReadResult.Complete(source);
        return new BuildCompanionDevelopmentSnapshot().Execute(
            candidateRead,
            new CompanionDevelopmentSnapshotRequest(profile.Identity),
            TestContext.Current.CancellationToken);
    }

    private static CandidateProfileSourceVersions Versions(
        string gameDataVersion = VerifiedCompanionDevelopmentObjectives
            .SupportedGameDataVersion) => new(
        Sha,
        gameDataVersion,
        VerifiedCompanionDevelopmentObjectives.ProfileMappingVersion,
        VerifiedCompanionDevelopmentObjectives.DisciplineCatalogVersion,
        VerifiedCompanionDevelopmentObjectives.FingerprintSchemaVersion);

    private static CandidateProfileFieldIdentity Capability() => new(
        CandidateProfileField.BaseMartialQualification,
        Martial(0));

    private static CandidateDisciplineIdentity Martial(short type) => new(
        CandidateDisciplineDomain.Martial,
        type);

    private static CandidateFactProvenance Provenance(string identity) => new(
        CandidateEvidenceSourceKind.ConfiguredSave,
        identity,
        "1",
        Sha);

    private static CandidateProfileFact Confirmed(
        short value,
        CandidateProfileFieldIdentity? capability = null,
        string saveSha256 = Sha)
    {
        var provenance = new CandidateFactProvenance(
            CandidateEvidenceSourceKind.ConfiguredSave,
            "CONFIGURED_SAVE",
            "1",
            saveSha256);
        return CandidateProfileFact.Confirmed(
            capability ?? Capability(),
            CandidateFactValue.Int16(value),
            provenance,
            [new CandidateEvidenceReference("CURRENT_FACT", provenance)]);
    }

    private static CandidateProfileFact Conflicting()
    {
        var first = Provenance("FIRST_SOURCE");
        var second = Provenance("SECOND_SOURCE");
        return CandidateProfileFact.Conflicting(
            Capability(),
            [
                new CandidateConflictValue(
                    CandidateFactValue.Int16(40),
                    first,
                    []),
                new CandidateConflictValue(
                    CandidateFactValue.Int16(60),
                    second,
                    [])
            ],
            new CandidateConflictDecision(
                CandidateConflictDecisionKind.Unresolved,
                "NO_PRECEDENCE"),
            []);
    }

    private sealed class AdvancingTimeProvider(TimeSpan step) : TimeProvider
    {
        private long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp()
        {
            var current = _timestamp;
            _timestamp += step.Ticks;
            return current;
        }
    }
}
