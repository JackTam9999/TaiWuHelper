using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Domain.UnitTests.CompanionDevelopment;

public sealed class CompanionDevelopmentPlannerTests
{
    [Theory]
    [InlineData((short)60, CompanionDevelopmentPlanOutcome.AlreadySatisfied)]
    [InlineData((short)50, CompanionDevelopmentPlanOutcome.AlreadySatisfied)]
    [InlineData((short)40, CompanionDevelopmentPlanOutcome.GapReported)]
    public void Gap_only_registry_never_fabricates_a_step(
        short current,
        CompanionDevelopmentPlanOutcome expected)
    {
        var fixture = Fixture(Confirmed(current));

        var plan = Plan(fixture);

        Assert.Equal(expected, plan.Outcome);
        Assert.Empty(plan.Phases);
        Assert.Empty(plan.Alternatives);
        Assert.Equal(0, plan.Coverage.RegisteredOpportunityCount);
        Assert.Equal(0, plan.Coverage.EvaluatedOpportunityCount);
        Assert.Equal(0, plan.Coverage.PhaseCount);
        Assert.Equal(0, plan.Coverage.StepCount);
        Assert.Equal(0, plan.Coverage.ExploredCombinationCount);
        Assert.Equal(0, plan.Coverage.RetainedAlternativeCount);
        Assert.DoesNotContain(
            CompanionDevelopmentPlanOutcome.PlanAvailable,
            new[] { plan.Outcome });
        if (expected == CompanionDevelopmentPlanOutcome.GapReported)
        {
            Assert.Equal(
                CompanionDevelopmentOpportunityEnumerationState.CompleteEmpty,
                plan.OpportunityEnumeration!.State);
        }
    }

    [Theory]
    [InlineData("MISSING", CompanionDevelopmentPlanOutcome.EvidenceIncomplete)]
    [InlineData("INCOMPLETE", CompanionDevelopmentPlanOutcome.EvidenceIncomplete)]
    [InlineData("STALE", CompanionDevelopmentPlanOutcome.Stale)]
    [InlineData("CONFLICTING", CompanionDevelopmentPlanOutcome.Conflict)]
    public void Unusable_current_evidence_keeps_its_plan_outcome(
        string state,
        CompanionDevelopmentPlanOutcome expected)
    {
        var fact = state switch
        {
            "MISSING" => null,
            "INCOMPLETE" => CandidateProfileFact.Incomplete(
                Capability(),
                Reason("CURRENT_INCOMPLETE"),
                []),
            "STALE" => CandidateProfileFact.Stale(
                Capability(),
                CandidateFactValue.Int16(40),
                Provenance(),
                Reason("CURRENT_STALE"),
                []),
            "CONFLICTING" => Conflicting(),
            _ => throw new InvalidOperationException()
        };

        var plan = Plan(Fixture(fact));

        Assert.Equal(expected, plan.Outcome);
        Assert.Empty(plan.Phases);
        Assert.Empty(plan.Alternatives);
        Assert.Null(plan.OpportunityEnumeration);
    }

    [Fact]
    public void Unsupported_source_never_falls_back_to_old_rules()
    {
        var versions = Versions(gameDataVersion: "UNSUPPORTED_VERSION");
        var baseline = Baseline(Confirmed(40), versions);
        var objective = Objective();
        var gaps = CompanionDevelopmentGapAnalyzer.Analyze(baseline, objective);
        var registry = SyntheticRegistry(
            versions,
            opportunities: [],
            candidateLimit: 0,
            supportedSource: CompanionDevelopmentObjectiveTests.SupportedSource(
                "UNSUPPORTED_VERSION"));

        var plan = CompanionDevelopmentPlanner.Plan(
            baseline,
            gaps,
            registry,
            opportunityEvaluations: [],
            CompanionDevelopmentPlanBounds.GapOnly(),
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(CompanionDevelopmentPlanOutcome.Unsupported, plan.Outcome);
        Assert.Empty(plan.Phases);
    }

    [Theory]
    [InlineData(
        CompanionOpportunityGateState.Unsatisfied,
        CompanionDevelopmentRequirementKind.CurrentState,
        CompanionDevelopmentPlanOutcome.Blocked)]
    [InlineData(
        CompanionOpportunityGateState.Unknown,
        CompanionDevelopmentRequirementKind.CurrentState,
        CompanionDevelopmentPlanOutcome.EvidenceIncomplete)]
    [InlineData(
        CompanionOpportunityGateState.Unknown,
        CompanionDevelopmentRequirementKind.ManualConfirmation,
        CompanionDevelopmentPlanOutcome.ManualConfirmationRequired)]
    [InlineData(
        CompanionOpportunityGateState.Conflicting,
        CompanionDevelopmentRequirementKind.CurrentState,
        CompanionDevelopmentPlanOutcome.Conflict)]
    [InlineData(
        CompanionOpportunityGateState.Unsupported,
        CompanionDevelopmentRequirementKind.UnsupportedMechanic,
        CompanionDevelopmentPlanOutcome.Unsupported)]
    [InlineData(
        CompanionOpportunityGateState.FuturePrerequisite,
        CompanionDevelopmentRequirementKind.FuturePrerequisite,
        CompanionDevelopmentPlanOutcome.Blocked)]
    public void Hard_gate_state_decides_before_contribution_selection(
        CompanionOpportunityGateState gateState,
        CompanionDevelopmentRequirementKind requirementKind,
        CompanionDevelopmentPlanOutcome expected)
    {
        var evidence = Evidence();
        var requirement = CompanionDevelopmentOpportunityTests.Requirement(
            "PLANNER_REQUIREMENT",
            requirementKind,
            evidence);
        var opportunity = CompanionDevelopmentOpportunityTests.Definition(
            "PLANNER_OPPORTUNITY",
            requirements: [requirement],
            evidence: evidence);
        var registry = SyntheticRegistry(
            Versions(),
            [opportunity],
            candidateLimit: 1);
        var limitation = gateState is CompanionOpportunityGateState.Unknown
            or CompanionOpportunityGateState.Conflicting
            or CompanionOpportunityGateState.Unsupported
            or CompanionOpportunityGateState.FuturePrerequisite
                ? GateLimitation(gateState)
                : null;
        var gate = new CompanionOpportunityRequirementEvaluation(
            requirement,
            gateState,
            [evidence],
            limitation);
        var evaluation = new CompanionDevelopmentOpportunityEvaluation(
            opportunity,
            Versions(),
            [gate]);
        var fixture = Fixture(Confirmed(40), registry);

        var plan = Plan(
            fixture,
            evaluations: [evaluation],
            bounds: Bounds(maximumOpportunityEvaluations: 1));

        Assert.Equal(expected, plan.Outcome);
        Assert.Equal(1, plan.Coverage.ExaminedOpportunityCount);
        Assert.Equal(1, plan.Coverage.EvaluatedOpportunityCount);
        Assert.Null(plan.OpportunityEnumeration);
        Assert.Empty(plan.Phases);
        Assert.Empty(plan.Alternatives);
    }

    [Fact]
    public void Satisfied_synthetic_gates_still_cannot_bypass_evidence_gate()
    {
        var evidence = Evidence();
        var opportunity = CompanionDevelopmentOpportunityTests.Definition(
            "SATISFIED_SYNTHETIC",
            evidence: evidence);
        var registry = SyntheticRegistry(
            Versions(),
            [opportunity],
            candidateLimit: 1);
        var gate = new CompanionOpportunityRequirementEvaluation(
            Assert.Single(opportunity.Requirements),
            CompanionOpportunityGateState.Satisfied,
            [evidence],
            limitation: null);
        var evaluation = new CompanionDevelopmentOpportunityEvaluation(
            opportunity,
            Versions(),
            [gate]);

        var plan = Plan(
            Fixture(Confirmed(40), registry),
            evaluations: [evaluation],
            bounds: Bounds(maximumOpportunityEvaluations: 1));

        Assert.Equal(CompanionDevelopmentPlanOutcome.Unsupported, plan.Outcome);
        Assert.NotNull(plan.OpportunityEnumeration);
        Assert.Empty(plan.Phases);
        Assert.Contains(
            plan.Limitations,
            item => item.Kind == CompanionDevelopmentLimitationKind.PlanUnavailable);
    }

    [Fact]
    public void Missing_gate_evaluation_is_evidence_incomplete()
    {
        var opportunity = CompanionDevelopmentOpportunityTests.Definition(
            "MISSING_EVALUATION");
        var registry = SyntheticRegistry(
            Versions(),
            [opportunity],
            candidateLimit: 1);

        var plan = Plan(
            Fixture(Confirmed(40), registry),
            evaluations: [],
            bounds: Bounds(maximumOpportunityEvaluations: 1));

        Assert.Equal(
            CompanionDevelopmentPlanOutcome.EvidenceIncomplete,
            plan.Outcome);
        Assert.Equal(1, plan.Coverage.ExaminedOpportunityCount);
        Assert.Equal(0, plan.Coverage.EvaluatedOpportunityCount);
    }

    [Fact]
    public void Opportunity_and_elapsed_bounds_are_typed_in_coverage()
    {
        var opportunity = CompanionDevelopmentOpportunityTests.Definition(
            "BOUNDED_OPPORTUNITY");
        var registry = SyntheticRegistry(
            Versions(),
            [opportunity],
            candidateLimit: 1);
        var fixture = Fixture(Confirmed(40), registry);

        var opportunityBound = Plan(
            fixture,
            bounds: CompanionDevelopmentPlanBounds.GapOnly());
        var elapsedBound = Plan(
            Fixture(Confirmed(40)),
            bounds: CompanionDevelopmentPlanBounds.GapOnly(),
            timeProvider: new AdvancingTimeProvider(TimeSpan.FromSeconds(3)));

        Assert.Equal(
            CompanionDevelopmentPlanOutcome.Bounded,
            opportunityBound.Outcome);
        Assert.Equal(
            [CompanionDevelopmentPlanBoundKind.OpportunityEvaluations],
            opportunityBound.Coverage.ReachedBounds);
        Assert.Equal(
            CompanionDevelopmentPlanOutcome.Bounded,
            elapsedBound.Outcome);
        Assert.Equal(
            [CompanionDevelopmentPlanBoundKind.Elapsed],
            elapsedBound.Coverage.ReachedBounds);
    }

    [Fact]
    public void Cancellation_is_a_typed_zero_work_result()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var fixture = Fixture(Confirmed(40));
        var plan = CompanionDevelopmentPlanner.Plan(
            fixture.Baseline,
            fixture.Gaps,
            fixture.Registry,
            opportunityEvaluations: [],
            CompanionDevelopmentPlanBounds.GapOnly(),
            cancellationToken: cancellation.Token);

        Assert.Equal(CompanionDevelopmentPlanOutcome.Cancelled, plan.Outcome);
        Assert.Equal(
            CompanionDevelopmentPlanTerminator.Cancelled,
            plan.Coverage.Terminator);
        Assert.Equal(0, plan.Coverage.ExaminedOpportunityCount);
        Assert.Empty(plan.Phases);
    }

    [Fact]
    public void Objective_comparison_conflict_never_creates_a_universal_plan()
    {
        var fixture = Fixture(Confirmed(40));
        var evidence = Evidence();
        var other = CompanionDevelopmentObjectiveTests.Objective(
            "OTHER_OBJECTIVE",
            [CompanionCapabilityTarget.Exact(Capability(), 20, [evidence])]);
        var comparison = CompanionDevelopmentObjectiveComparer.Compare(
            fixture.Objective,
            other);

        var plan = Plan(fixture, objectiveComparison: comparison);

        Assert.Equal(CompanionDevelopmentPlanOutcome.Conflict, plan.Outcome);
        Assert.Same(comparison, plan.ObjectiveComparison);
        Assert.Empty(plan.Phases);
        Assert.Empty(plan.Alternatives);
    }

    [Fact]
    public void Repeated_semantics_ignore_elapsed_diagnostics()
    {
        var fixture = Fixture(Confirmed(40));
        var first = Plan(
            fixture,
            timeProvider: new AdvancingTimeProvider(
                TimeSpan.FromMilliseconds(1)));
        var second = Plan(
            fixture,
            timeProvider: new AdvancingTimeProvider(
                TimeSpan.FromMilliseconds(2)));

        Assert.NotEqual(first.Coverage.Elapsed, second.Coverage.Elapsed);
        Assert.Equal(first.Coverage.Fingerprint, second.Coverage.Fingerprint);
        Assert.Equal(first.Fingerprint, second.Fingerprint);
    }

    [Fact]
    public void Phase_and_step_contracts_retain_structured_explanation()
    {
        var fixture = Fixture(Confirmed(40));
        var gap = Assert.Single(fixture.Gaps.Gaps);
        var evidence = Evidence();
        var opportunity = CompanionDevelopmentOpportunityTests.Definition(
            "STRUCTURED_STEP",
            evidence: evidence);
        var gate = new CompanionOpportunityRequirementEvaluation(
            Assert.Single(opportunity.Requirements),
            CompanionOpportunityGateState.Satisfied,
            [evidence],
            limitation: null);
        var evaluation = new CompanionDevelopmentOpportunityEvaluation(
            opportunity,
            Versions(),
            [gate]);
        var checkpoint = new CompanionDevelopmentCheckpoint(
            "REREAD_AFTER_PHASE",
            CompanionDevelopmentCheckpointKind.FreshSnapshot,
            [evidence],
            new CompanionDevelopmentLimitation(
                "FRESH_SNAPSHOT_REQUIRED",
                CompanionDevelopmentLimitationKind.CurrentEvidenceStale));
        var step = new CompanionDevelopmentStep(
            "STEP_ONE",
            gap,
            evaluation,
            checkpoint,
            [evidence],
            new CompanionDevelopmentLimitation(
                "SYNTHETIC_ONLY",
                CompanionDevelopmentLimitationKind.PlanUnavailable));
        var phase = new CompanionDevelopmentPhase(
            "PHASE_ONE",
            ordinal: 1,
            isCurrentlyExecutable: true,
            opportunity.Requirements,
            [step],
            checkpoint,
            [evidence],
            new CompanionDevelopmentLimitation(
                "SYNTHETIC_ONLY",
                CompanionDevelopmentLimitationKind.PlanUnavailable));

        Assert.Same(gap, step.TargetGap);
        Assert.Same(opportunity.Contribution, step.OpportunityEvaluation.Opportunity.Contribution);
        Assert.Equal(opportunity.Requirements, step.HardRequirements.Select(
            item => item.Requirement));
        Assert.Same(checkpoint, step.ExpectedCheckpoint);
        Assert.Single(phase.Steps);
        Assert.True(phase.IsCurrentlyExecutable);
        Assert.Throws<ArgumentException>(() => new CompanionDevelopmentPhase(
            "PHASE_TWO",
            ordinal: 2,
            isCurrentlyExecutable: true,
            opportunity.Requirements,
            [step],
            checkpoint,
            [evidence],
            new CompanionDevelopmentLimitation(
                "SYNTHETIC_ONLY",
                CompanionDevelopmentLimitationKind.PlanUnavailable)));
    }

    [Fact]
    public void Invalid_bounds_and_cross_revision_inputs_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CompanionDevelopmentPlanBounds(
            maximumOpportunityEvaluations: -1,
            maximumPhases: 0,
            maximumSteps: 0,
            maximumExploredCombinations: 0,
            maximumRetainedAlternatives: 0,
            maximumElapsed: TimeSpan.FromSeconds(1)));

        var fixture = Fixture(Confirmed(40));
        var otherVersions = Versions(saveSha256: new string('B', 64));
        var foreignRegistry = SyntheticRegistry(
            otherVersions,
            opportunities: [],
            candidateLimit: 0);
        Assert.Throws<ArgumentException>(() => CompanionDevelopmentPlanner.Plan(
            fixture.Baseline,
            fixture.Gaps,
            foreignRegistry,
            opportunityEvaluations: [],
            CompanionDevelopmentPlanBounds.GapOnly(),
            cancellationToken: TestContext.Current.CancellationToken));
    }

    private const string Sha =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    private const string SnapshotFingerprint =
        "CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC";

    private static PlannerFixture Fixture(
        CandidateProfileFact? fact,
        CompanionDevelopmentOpportunityRegistry? registry = null)
    {
        var baseline = Baseline(fact);
        var objective = Objective();
        var gaps = CompanionDevelopmentGapAnalyzer.Analyze(baseline, objective);
        var resolvedRegistry = registry
            ?? VerifiedCompanionDevelopmentOpportunityRegistry.ResolveCurrent(
                baseline.SourceVersions,
                TestContext.Current.CancellationToken)
                .Registry!;
        return new PlannerFixture(
            baseline,
            objective,
            gaps,
            resolvedRegistry);
    }

    private static CompanionDevelopmentPlan Plan(
        PlannerFixture fixture,
        IEnumerable<CompanionDevelopmentOpportunityEvaluation>? evaluations = null,
        CompanionDevelopmentPlanBounds? bounds = null,
        CompanionDevelopmentObjectiveComparison? objectiveComparison = null,
        TimeProvider? timeProvider = null) =>
        CompanionDevelopmentPlanner.Plan(
            fixture.Baseline,
            fixture.Gaps,
            fixture.Registry,
            evaluations ?? [],
            bounds ?? CompanionDevelopmentPlanBounds.GapOnly(),
            objectiveComparison,
            timeProvider,
            TestContext.Current.CancellationToken);

    private static CompanionDevelopmentPlanBounds Bounds(
        int maximumOpportunityEvaluations) => new(
        maximumOpportunityEvaluations,
        maximumPhases: 0,
        maximumSteps: 0,
        maximumExploredCombinations: 0,
        maximumRetainedAlternatives: 0,
        maximumElapsed: TimeSpan.FromSeconds(2));

    private static CompanionDevelopmentObjective Objective() =>
        VerifiedCompanionDevelopmentObjectives.CreateMartialBaseAptitudeTarget(
            CompanionDevelopmentObjectiveTests.Martial(0),
            50);

    private static CandidateProfileFieldIdentity Capability() =>
        CompanionDevelopmentObjectiveTests.Capability();

    private static CandidateProfileSourceVersions Versions(
        string? saveSha256 = null,
        string gameDataVersion = VerifiedCompanionDevelopmentObjectives
            .SupportedGameDataVersion) => new(
        saveSha256 ?? Sha,
        gameDataVersion,
        VerifiedCompanionDevelopmentObjectives.ProfileMappingVersion,
        VerifiedCompanionDevelopmentObjectives.DisciplineCatalogVersion,
        VerifiedCompanionDevelopmentObjectives.FingerprintSchemaVersion);

    private static CandidateFactProvenance Provenance() => new(
        CandidateEvidenceSourceKind.ConfiguredSave,
        "CONFIGURED_SAVE",
        "1",
        Sha);

    private static CandidateProfileFact Confirmed(short value)
    {
        var provenance = Provenance();
        return CandidateProfileFact.Confirmed(
            Capability(),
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

    private static CandidateUnavailableReason Reason(string code) => new(
        code,
        "Synthetic unavailable evidence.");

    private static CompanionDevelopmentBaseline Baseline(
        CandidateProfileFact? fact,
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
            fact)],
        [CompanionDevelopmentObjectiveTests.Evidence()],
        [new CompanionDevelopmentLimitation(
            "LIVE_MODIFIERS_UNAVAILABLE",
            CompanionDevelopmentLimitationKind.LiveModifierUnavailable)]);

    private static CompanionDevelopmentOpportunityRegistry SyntheticRegistry(
        CandidateProfileSourceVersions versions,
        IEnumerable<CompanionDevelopmentOpportunityDefinition> opportunities,
        int candidateLimit,
        CompanionDevelopmentSupportedSource? supportedSource = null) => new(
        new CompanionDevelopmentOpportunityRegistryIdentity("SYNTHETIC_REGISTRY"),
        "1",
        versions,
        [supportedSource ?? CompanionDevelopmentObjectiveTests.SupportedSource()],
        opportunities,
        [Evidence()],
        [new CompanionDevelopmentLimitation(
            "SYNTHETIC_REGISTRY_NOT_AUTHORIZED",
            CompanionDevelopmentLimitationKind.PlanUnavailable)],
        candidateLimit);

    private static CompanionDevelopmentEvidenceReference Evidence() =>
        CompanionDevelopmentObjectiveTests.Evidence("PLANNER_SYNTHETIC_EVIDENCE");

    private static CompanionDevelopmentLimitation GateLimitation(
        CompanionOpportunityGateState state) => new(
        $"PLANNER_GATE_{state}",
        state switch
        {
            CompanionOpportunityGateState.Conflicting =>
                CompanionDevelopmentLimitationKind.RequirementConflicting,
            CompanionOpportunityGateState.Unsupported =>
                CompanionDevelopmentLimitationKind.RequirementUnsupported,
            CompanionOpportunityGateState.FuturePrerequisite =>
                CompanionDevelopmentLimitationKind.FuturePrerequisite,
            _ => CompanionDevelopmentLimitationKind.RequirementUnknown
        });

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

    private sealed record PlannerFixture(
        CompanionDevelopmentBaseline Baseline,
        CompanionDevelopmentObjective Objective,
        CompanionDevelopmentGapAnalysis Gaps,
        CompanionDevelopmentOpportunityRegistry Registry);
}
