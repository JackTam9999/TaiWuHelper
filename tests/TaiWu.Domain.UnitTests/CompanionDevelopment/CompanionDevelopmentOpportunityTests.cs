using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Domain.UnitTests.CompanionDevelopment;

public sealed class CompanionDevelopmentOpportunityTests
{
    [Fact]
    public void Definition_retains_versioned_contribution_requirements_and_limits()
    {
        var opportunity = Definition("SYNTHETIC_TRAINING");

        Assert.Equal("SYNTHETIC_TRAINING", opportunity.Identity.Value);
        Assert.Equal("1", opportunity.SemanticVersion);
        Assert.Equal(
            CompanionDevelopmentOpportunityKind.Training,
            opportunity.Kind);
        Assert.Single(opportunity.SupportedSources);
        Assert.Equal(
            CompanionDevelopmentContributionKind.ExactNumericIncrease,
            opportunity.Contribution.Kind);
        Assert.Single(opportunity.Requirements);
        Assert.NotEmpty(opportunity.Evidence);
        Assert.Equal(
            CompanionDevelopmentLimitationKind.ReachabilityUnknown,
            opportunity.Limitation.Kind);
        Assert.Equal(64, opportunity.Fingerprint.Length);
        Assert.DoesNotContain(
            typeof(CompanionDevelopmentOpportunityDefinition).GetProperties(),
            property => property.Name.Contains(
                    "Available",
                    StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains(
                    "Success",
                    StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains(
                    "Reachable",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Requirement_contract_distinguishes_every_evidence_gate_concept()
    {
        var evidence = Evidence();
        var rules = Enum.GetValues<CompanionDevelopmentRequirementKind>()
            .Select(kind => Requirement(
                $"REQUIREMENT_{kind.ToString().ToUpperInvariant()}",
                kind,
                evidence))
            .ToArray();

        Assert.Equal(12, rules.Length);
        Assert.Equal(
            Enum.GetValues<CompanionDevelopmentRequirementKind>(),
            rules.Select(item => item.Kind));
    }

    [Theory]
    [InlineData(CompanionOpportunityGateState.Satisfied)]
    [InlineData(CompanionOpportunityGateState.Unsatisfied)]
    [InlineData(CompanionOpportunityGateState.Unknown)]
    [InlineData(CompanionOpportunityGateState.Conflicting)]
    [InlineData(CompanionOpportunityGateState.Unsupported)]
    [InlineData(CompanionOpportunityGateState.FuturePrerequisite)]
    public void Evaluation_preserves_every_gate_state(
        CompanionOpportunityGateState state)
    {
        var evidence = Evidence();
        var opportunity = Definition("SYNTHETIC_GATE", evidence: evidence);
        var rule = Assert.Single(opportunity.Requirements);
        var unresolved = state is CompanionOpportunityGateState.Unknown
            or CompanionOpportunityGateState.Conflicting
            or CompanionOpportunityGateState.Unsupported
            or CompanionOpportunityGateState.FuturePrerequisite;
        var gate = new CompanionOpportunityRequirementEvaluation(
            rule,
            state,
            [evidence],
            unresolved ? GateLimitation(state) : null);

        var evaluation = new CompanionDevelopmentOpportunityEvaluation(
            opportunity,
            CompanionDevelopmentOpportunityRegistryTests.Versions(),
            [gate]);

        Assert.Equal(state, evaluation.State);
        Assert.Equal(state, Assert.Single(evaluation.Gates).State);
    }

    [Fact]
    public void Gate_precedence_and_fingerprint_are_canonical()
    {
        var evidence = Evidence();
        var firstRule = Requirement(
            "FIRST_REQUIREMENT",
            CompanionDevelopmentRequirementKind.CurrentState,
            evidence);
        var secondRule = Requirement(
            "SECOND_REQUIREMENT",
            CompanionDevelopmentRequirementKind.Resource,
            evidence);
        var opportunity = Definition(
            "SYNTHETIC_ORDER",
            requirements: [secondRule, firstRule],
            evidence: evidence);
        var satisfied = new CompanionOpportunityRequirementEvaluation(
            firstRule,
            CompanionOpportunityGateState.Satisfied,
            [evidence],
            limitation: null);
        var unknown = new CompanionOpportunityRequirementEvaluation(
            secondRule,
            CompanionOpportunityGateState.Unknown,
            [evidence],
            GateLimitation(CompanionOpportunityGateState.Unknown));

        var forward = new CompanionDevelopmentOpportunityEvaluation(
            opportunity,
            CompanionDevelopmentOpportunityRegistryTests.Versions(),
            [satisfied, unknown]);
        var reverse = new CompanionDevelopmentOpportunityEvaluation(
            opportunity,
            CompanionDevelopmentOpportunityRegistryTests.Versions(),
            [unknown, satisfied]);

        Assert.Equal(CompanionOpportunityGateState.Unknown, forward.State);
        Assert.Equal(forward.Fingerprint, reverse.Fingerprint);
    }

    [Fact]
    public void Registry_rejects_duplicate_ambiguous_and_cross_version_definitions()
    {
        var first = Definition("FIRST", CompanionDevelopmentOpportunityKind.Training);
        var duplicateIdentity = Definition(
            "FIRST",
            CompanionDevelopmentOpportunityKind.Study);
        var ambiguous = Definition(
            "AMBIGUOUS",
            CompanionDevelopmentOpportunityKind.Training);
        var crossVersion = Definition(
            "CROSS_VERSION",
            supportedSource: CompanionDevelopmentObjectiveTests.SupportedSource(
                "OTHER_VERSION"));

        Assert.Throws<ArgumentException>(() => Registry(
            [first, duplicateIdentity],
            candidateLimit: 2));
        Assert.Throws<ArgumentException>(() => Registry(
            [first, ambiguous],
            candidateLimit: 2));
        Assert.Throws<ArgumentException>(() => Registry(
            [crossVersion],
            candidateLimit: 1));
    }

    [Fact]
    public void Definitions_reject_raw_text_empty_evidence_and_invalid_shapes()
    {
        var evidence = Evidence();
        var requirement = Requirement(
            "REQUIREMENT",
            CompanionDevelopmentRequirementKind.CurrentState,
            evidence);

        Assert.Throws<ArgumentException>(() =>
            new CompanionDevelopmentOpportunityIdentity("localized display text"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CompanionDevelopmentContribution.ExactNumericIncrease(
                CompanionDevelopmentObjectiveTests.Capability(),
                0,
                [evidence],
                ReachabilityLimitation()));
        Assert.Throws<ArgumentException>(() =>
            new CompanionDevelopmentOpportunityDefinition(
                new CompanionDevelopmentOpportunityIdentity("NO_EVIDENCE"),
                "1",
                CompanionDevelopmentOpportunityKind.Training,
                [CompanionDevelopmentObjectiveTests.SupportedSource()],
                Contribution(evidence),
                [requirement],
                evidence: [],
                ReachabilityLimitation()));
        Assert.Throws<ArgumentException>(() =>
            new CompanionDevelopmentOpportunityDefinition(
                new CompanionDevelopmentOpportunityIdentity("DUPLICATE_REQUIREMENT"),
                "1",
                CompanionDevelopmentOpportunityKind.Training,
                [CompanionDevelopmentObjectiveTests.SupportedSource()],
                Contribution(evidence),
                [
                    requirement,
                    Requirement(
                        requirement.Identity,
                        CompanionDevelopmentRequirementKind.Resource,
                        evidence)
                ],
                [evidence],
                ReachabilityLimitation()));
        Assert.Throws<ArgumentOutOfRangeException>(() => Registry(
            opportunities: [],
            candidateLimit:
                CompanionDevelopmentOpportunityRegistry.AbsoluteCandidateLimit + 1));
    }

    [Fact]
    public void Candidate_enumeration_is_bounded_canonical_and_explicit()
    {
        var first = Definition(
            "A_TRAINING",
            CompanionDevelopmentOpportunityKind.Training);
        var second = Definition(
            "B_STUDY",
            CompanionDevelopmentOpportunityKind.Study);
        var forwardRegistry = Registry([second, first], candidateLimit: 1);
        var reverseRegistry = Registry([first, second], candidateLimit: 1);

        var forward = forwardRegistry.EnumerateCandidates(
            CompanionDevelopmentOpportunityRegistryTests.Objective(),
            TestContext.Current.CancellationToken);
        var reverse = reverseRegistry.EnumerateCandidates(
            CompanionDevelopmentOpportunityRegistryTests.Objective(),
            TestContext.Current.CancellationToken);

        Assert.Equal(
            CompanionDevelopmentOpportunityEnumerationState.BoundReached,
            forward.State);
        Assert.Equal(2, forward.ExaminedCount);
        Assert.Equal("A_TRAINING", Assert.Single(forward.Candidates).Identity.Value);
        Assert.Contains(
            forward.Omissions,
            item => item.Kind
                == CompanionDevelopmentOpportunityOmissionKind
                    .CandidateBoundReached);
        Assert.Equal(forwardRegistry.Fingerprint, reverseRegistry.Fingerprint);
        Assert.Equal(forward.Fingerprint, reverse.Fingerprint);
    }

    [Fact]
    public void Objective_mismatch_is_omitted_without_implying_unavailability()
    {
        var opportunity = Definition("SYNTHETIC_MISMATCH");
        var registry = Registry([opportunity], candidateLimit: 1);
        var otherCapability = CompanionDevelopmentObjectiveTests.Capability(1);

        var result = registry.EnumerateCandidates(
            CompanionDevelopmentOpportunityRegistryTests.Objective(
                otherCapability),
            TestContext.Current.CancellationToken);

        Assert.Equal(
            CompanionDevelopmentOpportunityEnumerationState.CompleteEmpty,
            result.State);
        Assert.Empty(result.Candidates);
        Assert.Equal(
            CompanionDevelopmentOpportunityOmissionKind.ObjectiveCapabilityMismatch,
            Assert.Single(result.Omissions).Kind);
    }

    internal static CompanionDevelopmentOpportunityDefinition Definition(
        string identity,
        CompanionDevelopmentOpportunityKind kind =
            CompanionDevelopmentOpportunityKind.Training,
        CompanionDevelopmentSupportedSource? supportedSource = null,
        IEnumerable<CompanionDevelopmentRequirementRule>? requirements = null,
        CompanionDevelopmentEvidenceReference? evidence = null)
    {
        var reference = evidence ?? Evidence();
        return new CompanionDevelopmentOpportunityDefinition(
            new CompanionDevelopmentOpportunityIdentity(identity),
            "1",
            kind,
            [supportedSource ?? CompanionDevelopmentObjectiveTests.SupportedSource()],
            Contribution(reference),
            requirements ??
            [
                Requirement(
                    "CURRENT_STATE_REQUIREMENT",
                    CompanionDevelopmentRequirementKind.CurrentState,
                    reference)
            ],
            [reference],
            ReachabilityLimitation());
    }

    internal static CompanionDevelopmentOpportunityRegistry Registry(
        IEnumerable<CompanionDevelopmentOpportunityDefinition> opportunities,
        int candidateLimit)
    {
        var evidence = Evidence();
        return new CompanionDevelopmentOpportunityRegistry(
            new CompanionDevelopmentOpportunityRegistryIdentity("SYNTHETIC_REGISTRY"),
            "1",
            CompanionDevelopmentOpportunityRegistryTests.Versions(),
            [CompanionDevelopmentObjectiveTests.SupportedSource()],
            opportunities,
            [evidence],
            [new CompanionDevelopmentLimitation(
                "SYNTHETIC_LIMITATION",
                CompanionDevelopmentLimitationKind.ReachabilityUnknown)],
            candidateLimit);
    }

    internal static CompanionDevelopmentEvidenceReference Evidence() =>
        CompanionDevelopmentObjectiveTests.Evidence("SYNTHETIC_OPPORTUNITY_EVIDENCE");

    internal static CompanionDevelopmentRequirementRule Requirement(
        string identity,
        CompanionDevelopmentRequirementKind kind,
        CompanionDevelopmentEvidenceReference evidence) => new(
        identity,
        kind,
        "SUBJECT",
        "REQUIRED_VALUE",
        [evidence],
        new CompanionDevelopmentLimitation(
            $"{identity}_LIMITATION",
            CompanionDevelopmentLimitationKind.RequirementUnknown));

    private static CompanionDevelopmentContribution Contribution(
        CompanionDevelopmentEvidenceReference evidence) =>
        CompanionDevelopmentContribution.ExactNumericIncrease(
            CompanionDevelopmentObjectiveTests.Capability(),
            1,
            [evidence],
            ReachabilityLimitation());

    private static CompanionDevelopmentLimitation ReachabilityLimitation() =>
        new(
            "CONTRIBUTION_DOES_NOT_PROVE_REACHABILITY",
            CompanionDevelopmentLimitationKind.ReachabilityUnknown);

    private static CompanionDevelopmentLimitation GateLimitation(
        CompanionOpportunityGateState state) => new(
        $"GATE_{state}",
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
}
