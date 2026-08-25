using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace TaiWu.Domain.CompanionDevelopment;

public enum CompanionDevelopmentPlanOutcome
{
    AlreadySatisfied = 0,
    GapReported = 1,
    PlanAvailable = 2,
    ManualConfirmationRequired = 3,
    EvidenceIncomplete = 4,
    Blocked = 5,
    Stale = 6,
    Unsupported = 7,
    Conflict = 8,
    Bounded = 9,
    Cancelled = 10
}

public enum CompanionDevelopmentPlanBoundKind
{
    OpportunityEvaluations = 0,
    Phases = 1,
    Steps = 2,
    ExploredCombinations = 3,
    RetainedAlternatives = 4,
    Elapsed = 5
}

public enum CompanionDevelopmentPlanTerminator
{
    Completed = 0,
    BoundReached = 1,
    Cancelled = 2
}

public sealed record CompanionDevelopmentPlanBounds
{
    public const int AbsoluteOpportunityLimit = 256;
    public const int AbsolutePhaseLimit = 32;
    public const int AbsoluteStepLimit = 256;
    public const int AbsoluteCombinationLimit = 65_536;
    public const int AbsoluteAlternativeLimit = 256;

    public CompanionDevelopmentPlanBounds(
        int maximumOpportunityEvaluations,
        int maximumPhases,
        int maximumSteps,
        int maximumExploredCombinations,
        int maximumRetainedAlternatives,
        TimeSpan maximumElapsed)
    {
        MaximumOpportunityEvaluations = ValidateBound(
            maximumOpportunityEvaluations,
            AbsoluteOpportunityLimit,
            nameof(maximumOpportunityEvaluations));
        MaximumPhases = ValidateBound(
            maximumPhases,
            AbsolutePhaseLimit,
            nameof(maximumPhases));
        MaximumSteps = ValidateBound(
            maximumSteps,
            AbsoluteStepLimit,
            nameof(maximumSteps));
        MaximumExploredCombinations = ValidateBound(
            maximumExploredCombinations,
            AbsoluteCombinationLimit,
            nameof(maximumExploredCombinations));
        MaximumRetainedAlternatives = ValidateBound(
            maximumRetainedAlternatives,
            AbsoluteAlternativeLimit,
            nameof(maximumRetainedAlternatives));
        if (maximumElapsed <= TimeSpan.Zero
            || maximumElapsed > TimeSpan.FromSeconds(30))
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumElapsed),
                maximumElapsed,
                "Development planning elapsed time must be positive and at most 30 seconds.");
        }

        MaximumElapsed = maximumElapsed;
    }

    public int MaximumOpportunityEvaluations { get; }

    public int MaximumPhases { get; }

    public int MaximumSteps { get; }

    public int MaximumExploredCombinations { get; }

    public int MaximumRetainedAlternatives { get; }

    public TimeSpan MaximumElapsed { get; }

    public static CompanionDevelopmentPlanBounds GapOnly() => new(
        maximumOpportunityEvaluations: 0,
        maximumPhases: 0,
        maximumSteps: 0,
        maximumExploredCombinations: 0,
        maximumRetainedAlternatives: 0,
        maximumElapsed: TimeSpan.FromSeconds(2));

    internal string StableKey => string.Join('|',
        CompanionDevelopmentText.Number(MaximumOpportunityEvaluations),
        CompanionDevelopmentText.Number(MaximumPhases),
        CompanionDevelopmentText.Number(MaximumSteps),
        CompanionDevelopmentText.Number(MaximumExploredCombinations),
        CompanionDevelopmentText.Number(MaximumRetainedAlternatives),
        MaximumElapsed.Ticks.ToString(CultureInfo.InvariantCulture));

    private static int ValidateBound(
        int value,
        int maximum,
        string parameterName)
    {
        if (value is < 0 || value > maximum)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                $"A development planning bound must be from 0 through {maximum}.");
        }

        return value;
    }
}

public sealed class CompanionDevelopmentPlanCoverage
{
    public CompanionDevelopmentPlanCoverage(
        CompanionDevelopmentPlanBounds bounds,
        int registeredOpportunityCount,
        int examinedOpportunityCount,
        int evaluatedOpportunityCount,
        int phaseCount,
        int stepCount,
        int exploredCombinationCount,
        int retainedAlternativeCount,
        CompanionDevelopmentPlanTerminator terminator,
        IEnumerable<CompanionDevelopmentPlanBoundKind> reachedBounds,
        TimeSpan elapsed)
    {
        Bounds = bounds ?? throw new ArgumentNullException(nameof(bounds));
        RegisteredOpportunityCount = NonNegative(
            registeredOpportunityCount,
            nameof(registeredOpportunityCount));
        ExaminedOpportunityCount = NonNegative(
            examinedOpportunityCount,
            nameof(examinedOpportunityCount));
        EvaluatedOpportunityCount = NonNegative(
            evaluatedOpportunityCount,
            nameof(evaluatedOpportunityCount));
        PhaseCount = NonNegative(phaseCount, nameof(phaseCount));
        StepCount = NonNegative(stepCount, nameof(stepCount));
        ExploredCombinationCount = NonNegative(
            exploredCombinationCount,
            nameof(exploredCombinationCount));
        RetainedAlternativeCount = NonNegative(
            retainedAlternativeCount,
            nameof(retainedAlternativeCount));
        if (!Enum.IsDefined(terminator))
        {
            throw new ArgumentOutOfRangeException(
                nameof(terminator),
                terminator,
                "Unknown development-plan terminator.");
        }

        Terminator = terminator;
        ArgumentNullException.ThrowIfNull(reachedBounds);
        var copiedBounds = reachedBounds.ToImmutableArray();
        if (copiedBounds.Any(item => !Enum.IsDefined(item))
            || copiedBounds.Distinct().Count() != copiedBounds.Length)
        {
            throw new ArgumentException(
                "Reached development-plan bounds must be valid and unique.",
                nameof(reachedBounds));
        }

        ReachedBounds = [.. copiedBounds.Order()];
        if ((terminator == CompanionDevelopmentPlanTerminator.BoundReached)
            != !ReachedBounds.IsEmpty)
        {
            throw new ArgumentException(
                "Only a bound-reached plan retains reached bounds.",
                nameof(reachedBounds));
        }

        if (EvaluatedOpportunityCount > bounds.MaximumOpportunityEvaluations
            || PhaseCount > bounds.MaximumPhases
            || StepCount > bounds.MaximumSteps
            || ExploredCombinationCount > bounds.MaximumExploredCombinations
            || RetainedAlternativeCount > bounds.MaximumRetainedAlternatives)
        {
            throw new ArgumentException(
                "Development-plan work counts cannot exceed their bounds.");
        }

        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(elapsed),
                elapsed,
                "Elapsed development-plan time cannot be negative.");
        }

        Elapsed = elapsed;
        Fingerprint = CompanionDevelopmentText.Fingerprint(StableKey);
    }

    public CompanionDevelopmentPlanBounds Bounds { get; }

    public int RegisteredOpportunityCount { get; }

    public int ExaminedOpportunityCount { get; }

    public int EvaluatedOpportunityCount { get; }

    public int PhaseCount { get; }

    public int StepCount { get; }

    public int ExploredCombinationCount { get; }

    public int RetainedAlternativeCount { get; }

    public CompanionDevelopmentPlanTerminator Terminator { get; }

    public ImmutableArray<CompanionDevelopmentPlanBoundKind> ReachedBounds
    {
        get;
    }

    public TimeSpan Elapsed { get; }

    public string Fingerprint { get; }

    internal string StableKey => string.Join('|',
        Bounds.StableKey,
        CompanionDevelopmentText.Number(RegisteredOpportunityCount),
        CompanionDevelopmentText.Number(ExaminedOpportunityCount),
        CompanionDevelopmentText.Number(EvaluatedOpportunityCount),
        CompanionDevelopmentText.Number(PhaseCount),
        CompanionDevelopmentText.Number(StepCount),
        CompanionDevelopmentText.Number(ExploredCombinationCount),
        CompanionDevelopmentText.Number(RetainedAlternativeCount),
        CompanionDevelopmentText.EnumKey(Terminator),
        string.Join("~", ReachedBounds.Select(
            CompanionDevelopmentText.EnumKey)));

    private static int NonNegative(int value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "A development-plan count cannot be negative.");
        }

        return value;
    }
}

public enum CompanionDevelopmentCheckpointKind
{
    ManualConfirmation = 0,
    FreshSnapshot = 1,
    PhaseCompletion = 2
}

public sealed record CompanionDevelopmentCheckpoint
{
    public CompanionDevelopmentCheckpoint(
        string identity,
        CompanionDevelopmentCheckpointKind kind,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation)
    {
        Identity = CompanionDevelopmentText.Token(identity, nameof(identity));
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown development checkpoint kind.");
        }

        Kind = kind;
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "development checkpoint evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitation = limitation
            ?? throw new ArgumentNullException(nameof(limitation));
    }

    public string Identity { get; }

    public CompanionDevelopmentCheckpointKind Kind { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public CompanionDevelopmentLimitation Limitation { get; }

    internal string StableKey => string.Join('|',
        Identity,
        CompanionDevelopmentText.EnumKey(Kind),
        string.Join("||", Evidence.Select(item => item.StableKey)),
        Limitation.StableKey);
}

public sealed class CompanionDevelopmentStep
{
    public CompanionDevelopmentStep(
        string identity,
        CompanionCapabilityGap targetGap,
        CompanionDevelopmentOpportunityEvaluation opportunityEvaluation,
        CompanionDevelopmentCheckpoint expectedCheckpoint,
        IEnumerable<CompanionDevelopmentEvidenceReference> decisiveEvidence,
        CompanionDevelopmentLimitation limitation)
    {
        Identity = CompanionDevelopmentText.Token(identity, nameof(identity));
        TargetGap = targetGap ?? throw new ArgumentNullException(nameof(targetGap));
        OpportunityEvaluation = opportunityEvaluation
            ?? throw new ArgumentNullException(nameof(opportunityEvaluation));
        if (targetGap.Target.Capability
            != opportunityEvaluation.Opportunity.Contribution.Capability)
        {
            throw new ArgumentException(
                "A development step contribution must address its target gap.",
                nameof(opportunityEvaluation));
        }

        if (opportunityEvaluation.State
            is not (CompanionOpportunityGateState.Satisfied
                or CompanionOpportunityGateState.Unknown))
        {
            throw new ArgumentException(
                "A development step requires satisfied or manually confirmable hard gates.",
                nameof(opportunityEvaluation));
        }

        if (opportunityEvaluation.State == CompanionOpportunityGateState.Unknown
            && opportunityEvaluation.Gates.Any(item =>
                item.State == CompanionOpportunityGateState.Unknown
                && item.Requirement.Kind
                    != CompanionDevelopmentRequirementKind.ManualConfirmation))
        {
            throw new ArgumentException(
                "An unknown development step must be explicitly manually confirmable.",
                nameof(opportunityEvaluation));
        }

        ExpectedCheckpoint = expectedCheckpoint
            ?? throw new ArgumentNullException(nameof(expectedCheckpoint));
        DecisiveEvidence = CompanionDevelopmentCollections.CopyUnique(
            decisiveEvidence,
            item => item.StableKey,
            "development-step evidence",
            nameof(decisiveEvidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitation = limitation
            ?? throw new ArgumentNullException(nameof(limitation));
        Fingerprint = CompanionDevelopmentText.Fingerprint(StableKey);
    }

    public string Identity { get; }

    public CompanionCapabilityGap TargetGap { get; }

    public CompanionDevelopmentOpportunityEvaluation OpportunityEvaluation
    {
        get;
    }

    public ImmutableArray<CompanionOpportunityRequirementEvaluation>
        HardRequirements => OpportunityEvaluation.Gates;

    public CompanionDevelopmentCheckpoint ExpectedCheckpoint { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> DecisiveEvidence
    {
        get;
    }

    public CompanionDevelopmentLimitation Limitation { get; }

    public string Fingerprint { get; }

    internal string StableKey => string.Join('|',
        Identity,
        TargetGap.StableKey,
        OpportunityEvaluation.Fingerprint,
        ExpectedCheckpoint.StableKey,
        string.Join("||", DecisiveEvidence.Select(item => item.StableKey)),
        Limitation.StableKey);
}

public sealed class CompanionDevelopmentPhase
{
    public CompanionDevelopmentPhase(
        string identity,
        int ordinal,
        bool isCurrentlyExecutable,
        IEnumerable<CompanionDevelopmentRequirementRule> entryPrerequisites,
        IEnumerable<CompanionDevelopmentStep> steps,
        CompanionDevelopmentCheckpoint rereadCheckpoint,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation)
    {
        Identity = CompanionDevelopmentText.Token(identity, nameof(identity));
        if (ordinal is < 1 or > CompanionDevelopmentPlanBounds.AbsolutePhaseLimit)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ordinal),
                ordinal,
                "A development phase ordinal is outside the supported bound.");
        }

        if (ordinal > 1 && isCurrentlyExecutable)
        {
            throw new ArgumentException(
                "A later development phase cannot be currently executable.",
                nameof(isCurrentlyExecutable));
        }

        Ordinal = ordinal;
        IsCurrentlyExecutable = isCurrentlyExecutable;
        EntryPrerequisites = CompanionDevelopmentCollections.CopyUnique(
            entryPrerequisites,
            item => item.StableKey,
            "phase entry prerequisite",
            nameof(entryPrerequisites),
            uniqueKey: item => item.Identity);
        Steps = CompanionDevelopmentCollections.CopyUnique(
            steps,
            item => item.StableKey,
            "phase step",
            nameof(steps),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        RereadCheckpoint = rereadCheckpoint
            ?? throw new ArgumentNullException(nameof(rereadCheckpoint));
        if (ordinal > 1
            && rereadCheckpoint.Kind
                != CompanionDevelopmentCheckpointKind.FreshSnapshot)
        {
            throw new ArgumentException(
                "A later development phase requires a fresh-snapshot checkpoint.",
                nameof(rereadCheckpoint));
        }

        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "phase evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitation = limitation
            ?? throw new ArgumentNullException(nameof(limitation));
        Fingerprint = CompanionDevelopmentText.Fingerprint(StableKey);
    }

    public string Identity { get; }

    public int Ordinal { get; }

    public bool IsCurrentlyExecutable { get; }

    public ImmutableArray<CompanionDevelopmentRequirementRule> EntryPrerequisites
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentStep> Steps { get; }

    public CompanionDevelopmentCheckpoint RereadCheckpoint { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public CompanionDevelopmentLimitation Limitation { get; }

    public string Fingerprint { get; }

    internal string StableKey => string.Join('|',
        CompanionDevelopmentText.Number(Ordinal),
        Identity,
        IsCurrentlyExecutable ? "1" : "0",
        string.Join("||", EntryPrerequisites.Select(item => item.StableKey)),
        string.Join("||", Steps.Select(item => item.StableKey)),
        RereadCheckpoint.StableKey,
        string.Join("||", Evidence.Select(item => item.StableKey)),
        Limitation.StableKey);
}

public sealed class CompanionDevelopmentAlternative
{
    public CompanionDevelopmentAlternative(
        string identity,
        CompanionCapabilityGap targetGap,
        CompanionDevelopmentOpportunityEvaluation opportunityEvaluation,
        string reasonIdentity,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation limitation)
    {
        Identity = CompanionDevelopmentText.Token(identity, nameof(identity));
        TargetGap = targetGap ?? throw new ArgumentNullException(nameof(targetGap));
        OpportunityEvaluation = opportunityEvaluation
            ?? throw new ArgumentNullException(nameof(opportunityEvaluation));
        if (targetGap.Target.Capability
            != opportunityEvaluation.Opportunity.Contribution.Capability)
        {
            throw new ArgumentException(
                "A development alternative must remain local to its target gap.",
                nameof(opportunityEvaluation));
        }

        ReasonIdentity = CompanionDevelopmentText.Token(
            reasonIdentity,
            nameof(reasonIdentity));
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "development-alternative evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitation = limitation
            ?? throw new ArgumentNullException(nameof(limitation));
        Fingerprint = CompanionDevelopmentText.Fingerprint(StableKey);
    }

    public string Identity { get; }

    public CompanionCapabilityGap TargetGap { get; }

    public CompanionDevelopmentOpportunityEvaluation OpportunityEvaluation
    {
        get;
    }

    public string ReasonIdentity { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public CompanionDevelopmentLimitation Limitation { get; }

    public string Fingerprint { get; }

    internal string StableKey => string.Join('|',
        Identity,
        TargetGap.StableKey,
        OpportunityEvaluation.Fingerprint,
        ReasonIdentity,
        string.Join("||", Evidence.Select(item => item.StableKey)),
        Limitation.StableKey);
}

public sealed class CompanionDevelopmentPlan
{
    internal CompanionDevelopmentPlan(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentGapAnalysis gapAnalysis,
        CompanionDevelopmentOpportunityRegistry registry,
        CompanionDevelopmentOpportunityEnumeration? opportunityEnumeration,
        CompanionDevelopmentObjectiveComparison? objectiveComparison,
        CompanionDevelopmentPlanOutcome outcome,
        IEnumerable<CompanionDevelopmentPhase> phases,
        IEnumerable<CompanionDevelopmentAlternative> alternatives,
        CompanionDevelopmentPlanCoverage coverage,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> limitations)
    {
        Baseline = baseline ?? throw new ArgumentNullException(nameof(baseline));
        GapAnalysis = gapAnalysis
            ?? throw new ArgumentNullException(nameof(gapAnalysis));
        Registry = registry ?? throw new ArgumentNullException(nameof(registry));
        OpportunityEnumeration = opportunityEnumeration;
        ObjectiveComparison = objectiveComparison;
        if (!Enum.IsDefined(outcome))
        {
            throw new ArgumentOutOfRangeException(
                nameof(outcome),
                outcome,
                "Unknown development-plan outcome.");
        }

        Outcome = outcome;
        Phases = CompanionDevelopmentCollections.CopyUnique(
            phases,
            item => item.StableKey,
            "development phase",
            nameof(phases),
            uniqueKey: item => item.Identity);
        if (!Phases.Select(item => item.Ordinal)
            .SequenceEqual(Enumerable.Range(1, Phases.Length)))
        {
            throw new ArgumentException(
                "Development phases must use canonical contiguous ordinals.",
                nameof(phases));
        }

        Alternatives = CompanionDevelopmentCollections.CopyUnique(
            alternatives,
            item => item.StableKey,
            "development alternative",
            nameof(alternatives),
            uniqueKey: item => item.Identity);
        Coverage = coverage ?? throw new ArgumentNullException(nameof(coverage));
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "development-plan evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.StableKey,
            "development-plan limitation",
            nameof(limitations),
            uniqueKey: item => item.Identity);
        ValidateCoherence();
        Fingerprint = CreateFingerprint();
    }

    public CompanionDevelopmentBaseline Baseline { get; }

    public CompanionDevelopmentObjective Objective => GapAnalysis.Objective;

    public CompanionDevelopmentGapAnalysis GapAnalysis { get; }

    public CompanionDevelopmentOpportunityRegistry Registry { get; }

    public CompanionDevelopmentOpportunityEnumeration? OpportunityEnumeration
    {
        get;
    }

    public CompanionDevelopmentObjectiveComparison? ObjectiveComparison { get; }

    public CompanionDevelopmentPlanOutcome Outcome { get; }

    public ImmutableArray<CompanionDevelopmentPhase> Phases { get; }

    public ImmutableArray<CompanionDevelopmentAlternative> Alternatives { get; }

    public CompanionDevelopmentPlanCoverage Coverage { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    public string Fingerprint { get; }

    private void ValidateCoherence()
    {
        if (!string.Equals(
                Baseline.Fingerprint,
                GapAnalysis.Baseline.Fingerprint,
                StringComparison.Ordinal)
            || Baseline.SourceVersions != Registry.ResolvedSourceVersions)
        {
            throw new ArgumentException(
                "A development plan requires one coherent baseline and registry source version.");
        }

        if (Coverage.PhaseCount != Phases.Length
            || Coverage.StepCount != Phases.Sum(item => item.Steps.Length)
            || Coverage.RetainedAlternativeCount != Alternatives.Length)
        {
            throw new ArgumentException(
                "Development-plan coverage must match retained output counts.");
        }

        if (Outcome == CompanionDevelopmentPlanOutcome.PlanAvailable
                && Phases.IsEmpty
            || !Phases.IsEmpty
                && Outcome is not (CompanionDevelopmentPlanOutcome.PlanAvailable
                    or CompanionDevelopmentPlanOutcome
                        .ManualConfirmationRequired))
        {
            throw new ArgumentException(
                "Only an available or manually confirmable plan can retain phases.");
        }

        if ((Outcome == CompanionDevelopmentPlanOutcome.Bounded)
            != (Coverage.Terminator
                == CompanionDevelopmentPlanTerminator.BoundReached)
            || (Outcome == CompanionDevelopmentPlanOutcome.Cancelled)
            != (Coverage.Terminator
                == CompanionDevelopmentPlanTerminator.Cancelled))
        {
            throw new ArgumentException(
                "Development-plan outcome and search terminator are incoherent.");
        }
    }

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_PLAN|1\n")
            .Append(Baseline.Fingerprint)
            .Append('\n')
            .Append(GapAnalysis.Fingerprint)
            .Append('\n')
            .Append(Registry.Fingerprint)
            .Append('\n')
            .Append(OpportunityEnumeration?.Fingerprint ?? "NO_ENUMERATION")
            .Append('\n')
            .Append(ObjectiveComparison?.Fingerprint ?? "NO_COMPARISON")
            .Append('\n')
            .Append(CompanionDevelopmentText.EnumKey(Outcome))
            .Append('\n')
            .Append(Coverage.StableKey)
            .Append('\n');
        foreach (var phase in Phases)
        {
            canonical.Append("PHASE|").Append(phase.StableKey).Append('\n');
        }

        foreach (var alternative in Alternatives)
        {
            canonical
                .Append("ALTERNATIVE|")
                .Append(alternative.StableKey)
                .Append('\n');
        }

        foreach (var reference in Evidence)
        {
            canonical.Append("EVIDENCE|").Append(reference.StableKey).Append('\n');
        }

        foreach (var limitation in Limitations)
        {
            canonical
                .Append("LIMITATION|")
                .Append(limitation.StableKey)
                .Append('\n');
        }

        return CompanionDevelopmentText.Fingerprint(canonical.ToString());
    }
}
