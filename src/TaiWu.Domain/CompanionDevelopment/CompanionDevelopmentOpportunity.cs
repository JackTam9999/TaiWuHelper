using System.Collections.Immutable;
using System.Text;
using TaiWu.Domain.CompanionCandidates;

namespace TaiWu.Domain.CompanionDevelopment;

public enum CompanionDevelopmentOpportunityKind
{
    Training = 0,
    Study = 1,
    Equipment = 2,
    Teaching = 3,
    VillageRoleLearning = 4,
    BuildingBookTeaching = 5,
    FeatureChange = 6,
    Transfer = 7,
    Inheritance = 8,
    Other = 9
}

public enum CompanionDevelopmentContributionKind
{
    ExactNumericIncrease = 0,
    MinimumNumericIncrease = 1,
    CategoricalChange = 2
}

public sealed class CompanionDevelopmentContribution
{
    private CompanionDevelopmentContribution(
        CandidateProfileFieldIdentity capability,
        CompanionDevelopmentContributionKind kind,
        short? numericValue,
        string? categoricalValueIdentity,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation)
    {
        Capability = capability
            ?? throw new ArgumentNullException(nameof(capability));
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown opportunity-contribution kind.");
        }

        Kind = kind;
        NumericValue = numericValue;
        CategoricalValueIdentity = categoricalValueIdentity;
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "opportunity-contribution evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitation = limitation
            ?? throw new ArgumentNullException(nameof(limitation));
        if (Limitation.Kind
            != CompanionDevelopmentLimitationKind.ReachabilityUnknown)
        {
            throw new ArgumentException(
                "A contribution must retain the reachability-unknown limitation.",
                nameof(limitation));
        }

        ValidateShape();
    }

    public CandidateProfileFieldIdentity Capability { get; }

    public CompanionDevelopmentContributionKind Kind { get; }

    public short? NumericValue { get; }

    public string? CategoricalValueIdentity { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public CompanionDevelopmentLimitation Limitation { get; }

    internal string StableKey => string.Join('|',
        Capability.StableKey,
        CompanionDevelopmentText.EnumKey(Kind),
        NumericValue.HasValue
            ? CompanionDevelopmentText.Number(NumericValue.Value)
            : "NONE",
        CategoricalValueIdentity ?? "NONE",
        string.Join("||", Evidence.Select(item => item.StableKey)),
        Limitation.StableKey);

    public static CompanionDevelopmentContribution ExactNumericIncrease(
        CandidateProfileFieldIdentity capability,
        short value,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation) => new(
        capability,
        CompanionDevelopmentContributionKind.ExactNumericIncrease,
        ValidatePositive(value, nameof(value)),
        null,
        evidence,
        limitation);

    public static CompanionDevelopmentContribution MinimumNumericIncrease(
        CandidateProfileFieldIdentity capability,
        short value,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation) => new(
        capability,
        CompanionDevelopmentContributionKind.MinimumNumericIncrease,
        ValidatePositive(value, nameof(value)),
        null,
        evidence,
        limitation);

    public static CompanionDevelopmentContribution CategoricalChange(
        CandidateProfileFieldIdentity capability,
        string valueIdentity,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation) => new(
        capability,
        CompanionDevelopmentContributionKind.CategoricalChange,
        null,
        CompanionDevelopmentText.Token(valueIdentity, nameof(valueIdentity)),
        evidence,
        limitation);

    private static short ValidatePositive(short value, string parameterName)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "A verified numeric contribution must be positive.");
        }

        return value;
    }

    private void ValidateShape()
    {
        var valid = Kind switch
        {
            CompanionDevelopmentContributionKind.ExactNumericIncrease
                or CompanionDevelopmentContributionKind.MinimumNumericIncrease =>
                NumericValue > 0 && CategoricalValueIdentity is null,
            CompanionDevelopmentContributionKind.CategoricalChange =>
                !NumericValue.HasValue && CategoricalValueIdentity is not null,
            _ => false
        };
        if (!valid)
        {
            throw new ArgumentException(
                "Opportunity-contribution kind and value are contradictory.");
        }
    }
}

public enum CompanionDevelopmentRequirementKind
{
    Ownership = 0,
    Eligibility = 1,
    Access = 2,
    Relationship = 3,
    BookOrPage = 4,
    Resource = 5,
    Equipment = 6,
    Qualification = 7,
    CurrentState = 8,
    ManualConfirmation = 9,
    FuturePrerequisite = 10,
    UnsupportedMechanic = 11
}

public sealed record CompanionDevelopmentRequirementRule
{
    public CompanionDevelopmentRequirementRule(
        string identity,
        CompanionDevelopmentRequirementKind kind,
        string subjectIdentity,
        string requiredValueIdentity,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown opportunity-requirement kind.");
        }

        Identity = CompanionDevelopmentText.Token(identity, nameof(identity));
        Kind = kind;
        SubjectIdentity = CompanionDevelopmentText.Token(
            subjectIdentity,
            nameof(subjectIdentity));
        RequiredValueIdentity = CompanionDevelopmentText.Token(
            requiredValueIdentity,
            nameof(requiredValueIdentity));
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "opportunity-requirement evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitation = limitation
            ?? throw new ArgumentNullException(nameof(limitation));
    }

    public string Identity { get; }

    public CompanionDevelopmentRequirementKind Kind { get; }

    public string SubjectIdentity { get; }

    public string RequiredValueIdentity { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public CompanionDevelopmentLimitation Limitation { get; }

    internal string StableKey => string.Join('|',
        Identity,
        CompanionDevelopmentText.EnumKey(Kind),
        SubjectIdentity,
        RequiredValueIdentity,
        string.Join("||", Evidence.Select(item => item.StableKey)),
        Limitation.StableKey);
}

public sealed record CompanionDevelopmentOpportunityIdentity
{
    public CompanionDevelopmentOpportunityIdentity(string value)
    {
        Value = CompanionDevelopmentText.Token(value, nameof(value));
    }

    public string Value { get; }

    internal string StableKey => Value;
}

public sealed class CompanionDevelopmentOpportunityDefinition
{
    public CompanionDevelopmentOpportunityDefinition(
        CompanionDevelopmentOpportunityIdentity identity,
        string semanticVersion,
        CompanionDevelopmentOpportunityKind kind,
        IEnumerable<CompanionDevelopmentSupportedSource> supportedSources,
        CompanionDevelopmentContribution contribution,
        IEnumerable<CompanionDevelopmentRequirementRule> requirements,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        SemanticVersion = CompanionDevelopmentText.Token(
            semanticVersion,
            nameof(semanticVersion));
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown companion-development opportunity kind.");
        }

        Kind = kind;
        SupportedSources = CompanionDevelopmentCollections.CopyUnique(
            supportedSources,
            item => item.StableKey,
            "opportunity supported source",
            nameof(supportedSources),
            requireNonEmpty: true);
        Contribution = contribution
            ?? throw new ArgumentNullException(nameof(contribution));
        Requirements = CompanionDevelopmentCollections.CopyUnique(
            requirements,
            item => item.StableKey,
            "opportunity requirement",
            nameof(requirements),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "opportunity evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitation = limitation
            ?? throw new ArgumentNullException(nameof(limitation));
        Fingerprint = CreateFingerprint();
    }

    public CompanionDevelopmentOpportunityIdentity Identity { get; }

    public string SemanticVersion { get; }

    public CompanionDevelopmentOpportunityKind Kind { get; }

    public ImmutableArray<CompanionDevelopmentSupportedSource> SupportedSources
    {
        get;
    }

    public CompanionDevelopmentContribution Contribution { get; }

    public ImmutableArray<CompanionDevelopmentRequirementRule> Requirements
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public CompanionDevelopmentLimitation Limitation { get; }

    public string Fingerprint { get; }

    public bool Supports(CandidateProfileSourceVersions versions) =>
        SupportedSources.Any(item => item.Supports(versions));

    internal string AmbiguityKey => string.Join('|',
        CompanionDevelopmentText.EnumKey(Kind),
        Contribution.Capability.StableKey);

    internal string StableKey => string.Join('|',
        Identity.StableKey,
        SemanticVersion,
        Fingerprint);

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_OPPORTUNITY|1\n")
            .Append(Identity.StableKey)
            .Append('|')
            .Append(SemanticVersion)
            .Append('|')
            .Append(CompanionDevelopmentText.EnumKey(Kind))
            .Append('\n')
            .Append("CONTRIBUTION|")
            .Append(Contribution.StableKey)
            .Append('\n');
        foreach (var source in SupportedSources)
        {
            canonical.Append("SOURCE|").Append(source.StableKey).Append('\n');
        }

        foreach (var requirement in Requirements)
        {
            canonical
                .Append("REQUIREMENT|")
                .Append(requirement.StableKey)
                .Append('\n');
        }

        foreach (var reference in Evidence)
        {
            canonical.Append("EVIDENCE|").Append(reference.StableKey).Append('\n');
        }

        canonical.Append("LIMITATION|").Append(Limitation.StableKey).Append('\n');
        return CompanionDevelopmentText.Fingerprint(canonical.ToString());
    }
}

public enum CompanionOpportunityGateState
{
    Satisfied = 0,
    Unsatisfied = 1,
    Unknown = 2,
    Conflicting = 3,
    Unsupported = 4,
    FuturePrerequisite = 5
}

public sealed class CompanionOpportunityRequirementEvaluation
{
    public CompanionOpportunityRequirementEvaluation(
        CompanionDevelopmentRequirementRule requirement,
        CompanionOpportunityGateState state,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation? limitation)
    {
        Requirement = requirement
            ?? throw new ArgumentNullException(nameof(requirement));
        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(
                nameof(state),
                state,
                "Unknown opportunity-gate state.");
        }

        if ((state is CompanionOpportunityGateState.Unknown
                or CompanionOpportunityGateState.Conflicting
                or CompanionOpportunityGateState.Unsupported
                or CompanionOpportunityGateState.FuturePrerequisite)
            != (limitation is not null))
        {
            throw new ArgumentException(
                "Unresolved opportunity gates require one typed limitation, and resolved gates do not carry one.",
                nameof(limitation));
        }

        State = state;
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "opportunity-gate evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitation = limitation;
    }

    public CompanionDevelopmentRequirementRule Requirement { get; }

    public CompanionOpportunityGateState State { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public CompanionDevelopmentLimitation? Limitation { get; }

    internal string StableKey => string.Join('|',
        Requirement.Identity,
        CompanionDevelopmentText.EnumKey(State),
        string.Join("||", Evidence.Select(item => item.StableKey)),
        Limitation?.StableKey ?? "NONE");
}

public sealed class CompanionDevelopmentOpportunityEvaluation
{
    public CompanionDevelopmentOpportunityEvaluation(
        CompanionDevelopmentOpportunityDefinition opportunity,
        CandidateProfileSourceVersions sourceVersions,
        IEnumerable<CompanionOpportunityRequirementEvaluation> gates)
    {
        Opportunity = opportunity
            ?? throw new ArgumentNullException(nameof(opportunity));
        SourceVersions = sourceVersions
            ?? throw new ArgumentNullException(nameof(sourceVersions));
        if (!opportunity.Supports(sourceVersions))
        {
            throw new ArgumentException(
                "An opportunity evaluation must use a supported immutable snapshot version.",
                nameof(sourceVersions));
        }

        Gates = CompanionDevelopmentCollections.CopyUnique(
            gates,
            item => item.StableKey,
            "opportunity gate",
            nameof(gates),
            requireNonEmpty: true,
            uniqueKey: item => item.Requirement.Identity);
        if (Gates.Length != opportunity.Requirements.Length
            || Gates.Any(gate => opportunity.Requirements.All(requirement =>
                !string.Equals(
                    requirement.StableKey,
                    gate.Requirement.StableKey,
                    StringComparison.Ordinal))))
        {
            throw new ArgumentException(
                "An opportunity evaluation requires one gate for every declared requirement.",
                nameof(gates));
        }

        State = SelectState(Gates);
        Fingerprint = CreateFingerprint();
    }

    public CompanionDevelopmentOpportunityDefinition Opportunity { get; }

    public CandidateProfileSourceVersions SourceVersions { get; }

    public ImmutableArray<CompanionOpportunityRequirementEvaluation> Gates
    {
        get;
    }

    public CompanionOpportunityGateState State { get; }

    public string Fingerprint { get; }

    private static CompanionOpportunityGateState SelectState(
        IEnumerable<CompanionOpportunityRequirementEvaluation> gates)
    {
        var states = gates.Select(item => item.State).ToHashSet();
        foreach (var state in new[]
                 {
                     CompanionOpportunityGateState.Unsupported,
                     CompanionOpportunityGateState.Conflicting,
                     CompanionOpportunityGateState.Unknown,
                     CompanionOpportunityGateState.FuturePrerequisite,
                     CompanionOpportunityGateState.Unsatisfied
                 })
        {
            if (states.Contains(state))
            {
                return state;
            }
        }

        return CompanionOpportunityGateState.Satisfied;
    }

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_OPPORTUNITY_EVALUATION|1\n")
            .Append(Opportunity.Fingerprint)
            .Append('\n')
            .Append(SourceVersions.StableKey)
            .Append('\n')
            .Append(CompanionDevelopmentText.EnumKey(State))
            .Append('\n');
        foreach (var gate in Gates)
        {
            canonical.Append("GATE|").Append(gate.StableKey).Append('\n');
        }

        return CompanionDevelopmentText.Fingerprint(canonical.ToString());
    }
}
