using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Domain.UnitTests.CompanionDevelopment;

public sealed class CompanionDevelopmentBaselineAndGapTests
{
    [Theory]
    [InlineData((short)60, (short)50, CompanionCapabilityGapState.Satisfied, null)]
    [InlineData((short)50, (short)50, CompanionCapabilityGapState.Satisfied, null)]
    [InlineData((short)40, (short)50, CompanionCapabilityGapState.PositiveGap, 10)]
    [InlineData((short)0, (short)10, CompanionCapabilityGapState.PositiveGap, 10)]
    public void Minimum_gap_uses_exact_confirmed_numeric_values(
        short current,
        short target,
        CompanionCapabilityGapState expectedState,
        int? expectedGap)
    {
        var baseline = Baseline(Confirmed(current));
        var objective = VerifiedCompanionDevelopmentObjectives
            .CreateMartialBaseAptitudeTarget(
                CompanionDevelopmentObjectiveTests.Martial(0),
                target);

        var gap = Assert.Single(
            CompanionDevelopmentGapAnalyzer.Analyze(baseline, objective).Gaps);

        Assert.Equal(expectedState, gap.State);
        Assert.Equal(expectedGap, gap.NumericGap);
        Assert.Equal(current, gap.Current!.ConfirmedNumericValue);
    }

    [Theory]
    [InlineData("MISSING", CompanionCapabilityGapState.CurrentUnavailable)]
    [InlineData("INCOMPLETE", CompanionCapabilityGapState.CurrentUnavailable)]
    [InlineData("UNSUPPORTED", CompanionCapabilityGapState.CurrentUnavailable)]
    [InlineData("STALE", CompanionCapabilityGapState.CurrentStale)]
    [InlineData("CONFLICTING", CompanionCapabilityGapState.CurrentConflicting)]
    public void Unusable_current_evidence_never_becomes_zero(
        string state,
        CompanionCapabilityGapState expected)
    {
        var source = state switch
        {
            "MISSING" => null,
            "INCOMPLETE" => CandidateProfileFact.Incomplete(
                Capability(),
                Reason("CURRENT_MISSING"),
                []),
            "UNSUPPORTED" => CandidateProfileFact.Unsupported(
                Capability(),
                Reason("CURRENT_UNSUPPORTED"),
                []),
            "STALE" => CandidateProfileFact.Stale(
                Capability(),
                CandidateFactValue.Int16(45),
                Provenance(),
                Reason("CURRENT_STALE"),
                []),
            "CONFLICTING" => Conflicting(),
            _ => throw new InvalidOperationException()
        };
        var baseline = Baseline(source);
        var objective = VerifiedCompanionDevelopmentObjectives
            .CreateMartialBaseAptitudeTarget(
                CompanionDevelopmentObjectiveTests.Martial(0),
                50);

        var gap = Assert.Single(
            CompanionDevelopmentGapAnalyzer.Analyze(baseline, objective).Gaps);

        Assert.Equal(expected, gap.State);
        Assert.Null(gap.NumericGap);
        Assert.Null(gap.Current?.ConfirmedNumericValue);
        if (state == "STALE")
        {
            Assert.Equal((short?)45, gap.Current!.LastObservedNumericValue);
        }
    }

    [Fact]
    public void Unsupported_source_and_target_are_typed_without_arithmetic()
    {
        var baseline = Baseline(
            Confirmed(40),
            Versions(gameDataVersion: "UNSUPPORTED_VERSION"));
        var verified = VerifiedCompanionDevelopmentObjectives
            .CreateMartialBaseAptitudeTarget(
                CompanionDevelopmentObjectiveTests.Martial(0),
                50);
        var unsupportedTarget = CompanionCapabilityTarget.Unsupported(
            Capability(),
            new CompanionDevelopmentLimitation(
                "TARGET_UNSUPPORTED",
                CompanionDevelopmentLimitationKind.NonComparableTarget),
            [CompanionDevelopmentObjectiveTests.Evidence()]);
        var unsupportedObjective = CompanionDevelopmentObjectiveTests.Objective(
            "UNSUPPORTED_OBJECTIVE",
            [unsupportedTarget]);

        var sourceGap = Assert.Single(
            CompanionDevelopmentGapAnalyzer.Analyze(baseline, verified).Gaps);
        var targetGap = Assert.Single(
            CompanionDevelopmentGapAnalyzer.Analyze(
                Baseline(Confirmed(40)),
                unsupportedObjective).Gaps);

        Assert.Equal(
            CompanionCapabilityGapState.UnsupportedTarget,
            sourceGap.State);
        Assert.Equal(
            CompanionCapabilityGapState.UnsupportedTarget,
            targetGap.State);
        Assert.Null(sourceGap.NumericGap);
        Assert.Null(targetGap.NumericGap);
    }

    [Theory]
    [InlineData(CompanionCapabilityTargetKind.Exact, (short)60, CompanionCapabilityGapState.NonComparable)]
    [InlineData(CompanionCapabilityTargetKind.Exact, (short)40, CompanionCapabilityGapState.PositiveGap)]
    [InlineData(CompanionCapabilityTargetKind.Range, (short)70, CompanionCapabilityGapState.NonComparable)]
    [InlineData(CompanionCapabilityTargetKind.Range, (short)20, CompanionCapabilityGapState.PositiveGap)]
    [InlineData(CompanionCapabilityTargetKind.Categorical, (short)40, CompanionCapabilityGapState.NonComparable)]
    public void Other_target_shapes_do_not_invent_downward_or_categorical_arithmetic(
        CompanionCapabilityTargetKind kind,
        short current,
        CompanionCapabilityGapState expected)
    {
        var evidence = new[] { CompanionDevelopmentObjectiveTests.Evidence() };
        var target = kind switch
        {
            CompanionCapabilityTargetKind.Exact =>
                CompanionCapabilityTarget.Exact(Capability(), 50, evidence),
            CompanionCapabilityTargetKind.Range =>
                CompanionCapabilityTarget.Range(Capability(), 30, 60, evidence),
            CompanionCapabilityTargetKind.Categorical =>
                CompanionCapabilityTarget.Categorical(
                    Capability(),
                    "CATEGORY_A",
                    evidence),
            _ => throw new InvalidOperationException()
        };
        var objective = CompanionDevelopmentObjectiveTests.Objective(
            $"OBJECTIVE_{kind}_{current}",
            [target]);

        var gap = Assert.Single(CompanionDevelopmentGapAnalyzer.Analyze(
            Baseline(Confirmed(current)),
            objective).Gaps);

        Assert.Equal(expected, gap.State);
        Assert.Equal(
            expected == CompanionCapabilityGapState.PositiveGap ? 10 : null,
            gap.NumericGap);
    }

    [Fact]
    public void Baseline_is_canonical_source_bound_and_minimal()
    {
        var firstFact = new CompanionDevelopmentBaselineFact(
            CompanionDevelopmentObjectiveTests.Capability(1),
            CompanionDevelopmentBaselineFactKind.SavedBase,
            Confirmed(60, CompanionDevelopmentObjectiveTests.Capability(1)));
        var secondFact = new CompanionDevelopmentBaselineFact(
            Capability(),
            CompanionDevelopmentBaselineFactKind.SavedBase,
            Confirmed(40));
        var evidence = CompanionDevelopmentObjectiveTests.Evidence();
        var first = new CompanionDevelopmentBaseline(
            new CandidateIdentity(9),
            SnapshotFingerprint,
            Versions(),
            CandidateUniverseState.Eligible,
            "COMPANION_CANDIDATE_SOURCE_UNION",
            "1",
            "1",
            [firstFact, secondFact],
            [evidence],
            []);
        var second = new CompanionDevelopmentBaseline(
            new CandidateIdentity(9),
            SnapshotFingerprint,
            Versions(),
            CandidateUniverseState.Eligible,
            "COMPANION_CANDIDATE_SOURCE_UNION",
            "1",
            "1",
            [secondFact, firstFact],
            [evidence],
            []);

        Assert.Equal(first.Fingerprint, second.Fingerprint);
        Assert.Equal(2, first.Facts.Length);
        Assert.All(first.Facts, item => Assert.Same(
            item.SourceFact,
            first.FindFact(item.Capability)!.SourceFact));
        Assert.DoesNotContain(
            typeof(CompanionDevelopmentBaseline).GetProperties(),
            property => property.Name.Contains("Captured", StringComparison.Ordinal)
                || property.Name.Contains("Path", StringComparison.Ordinal));
    }

    [Fact]
    public void Baseline_rejects_duplicate_incoherent_or_invalid_source_identity()
    {
        var fact = new CompanionDevelopmentBaselineFact(
            Capability(),
            CompanionDevelopmentBaselineFactKind.SavedBase,
            Confirmed(40));
        Assert.Throws<ArgumentException>(() => new CompanionDevelopmentBaseline(
            new CandidateIdentity(9),
            SnapshotFingerprint,
            Versions(),
            CandidateUniverseState.Eligible,
            "SOURCE_RULE",
            "1",
            "1",
            [fact, fact],
            [CompanionDevelopmentObjectiveTests.Evidence()],
            []));
        Assert.Throws<ArgumentException>(() => new CompanionDevelopmentBaseline(
            new CandidateIdentity(9),
            "NOT_A_FINGERPRINT",
            Versions(),
            CandidateUniverseState.Eligible,
            "SOURCE_RULE",
            "1",
            "1",
            [fact],
            [CompanionDevelopmentObjectiveTests.Evidence()],
            []));
        var wrongProvenance = new CandidateFactProvenance(
            CandidateEvidenceSourceKind.ConfiguredSave,
            "CONFIGURED_SAVE",
            "1",
            OtherSha);
        var incoherent = CandidateProfileFact.Confirmed(
            Capability(),
            CandidateFactValue.Int16(40),
            wrongProvenance,
            []);
        Assert.Throws<ArgumentException>(() => Baseline(incoherent));
    }

    private const string Sha =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    private const string OtherSha =
        "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";

    private const string SnapshotFingerprint =
        "CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC";

    private static CandidateProfileFieldIdentity Capability() =>
        CompanionDevelopmentObjectiveTests.Capability();

    private static CandidateProfileSourceVersions Versions(
        string gameDataVersion = VerifiedCompanionDevelopmentObjectives
            .SupportedGameDataVersion) => new(
        Sha,
        gameDataVersion,
        "3",
        "1",
        "3");

    private static CandidateFactProvenance Provenance() => new(
        CandidateEvidenceSourceKind.ConfiguredSave,
        "CONFIGURED_SAVE",
        "1",
        Sha);

    private static CandidateUnavailableReason Reason(string code) => new(
        code,
        "Synthetic unavailable evidence.");

    private static CandidateProfileFact Confirmed(
        short value,
        CandidateProfileFieldIdentity? capability = null)
    {
        var provenance = Provenance();
        return CandidateProfileFact.Confirmed(
            capability ?? Capability(),
            CandidateFactValue.Int16(value),
            provenance,
            [new CandidateEvidenceReference("CURRENT_FACT", provenance)]);
    }

    private static CandidateProfileFact Conflicting()
    {
        var first = Provenance();
        var second = new CandidateFactProvenance(
            CandidateEvidenceSourceKind.ConfiguredSave,
            "SECOND_SOURCE",
            "1",
            Sha);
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

    private static CompanionDevelopmentBaseline Baseline(
        CandidateProfileFact? source,
        CandidateProfileSourceVersions? versions = null) => new(
        new CandidateIdentity(9),
        SnapshotFingerprint,
        versions ?? Versions(),
        CandidateUniverseState.Eligible,
        "COMPANION_CANDIDATE_SOURCE_UNION",
        "1",
        "1",
        [new CompanionDevelopmentBaselineFact(
            Capability(),
            CompanionDevelopmentBaselineFactKind.SavedBase,
            source)],
        [CompanionDevelopmentObjectiveTests.Evidence()],
        [new CompanionDevelopmentLimitation(
            "LIVE_MODIFIERS_UNAVAILABLE",
            CompanionDevelopmentLimitationKind.LiveModifierUnavailable)]);
}
