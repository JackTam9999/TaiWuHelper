using System.Collections.Immutable;
using System.Text;
using TaiWu.Domain.CompanionCandidates;

namespace TaiWu.Domain.CompanionDevelopment;

public enum CompanionCapabilityGapState
{
    Satisfied = 0,
    PositiveGap = 1,
    CurrentUnavailable = 2,
    CurrentStale = 3,
    CurrentConflicting = 4,
    UnsupportedTarget = 5,
    NonComparable = 6
}

public sealed class CompanionCapabilityGap
{
    internal CompanionCapabilityGap(
        CompanionCapabilityTarget target,
        CompanionDevelopmentBaselineFact? current,
        CompanionCapabilityGapState state,
        int? numericGap,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> limitations)
    {
        Target = target ?? throw new ArgumentNullException(nameof(target));
        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(
                nameof(state),
                state,
                "Unknown companion capability-gap state.");
        }

        if (current is not null && current.Capability != target.Capability)
        {
            throw new ArgumentException(
                "A capability gap must compare the same current and target capability.",
                nameof(current));
        }

        if ((state == CompanionCapabilityGapState.PositiveGap)
            != (numericGap > 0))
        {
            throw new ArgumentException(
                "Only a positive-gap state carries a positive numeric gap.",
                nameof(numericGap));
        }

        Current = current;
        State = state;
        NumericGap = numericGap;
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "gap evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.Identity,
            "gap limitation",
            nameof(limitations));
    }

    public CompanionCapabilityTarget Target { get; }

    public CompanionDevelopmentBaselineFact? Current { get; }

    public CompanionCapabilityGapState State { get; }

    public int? NumericGap { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    internal string StableKey => string.Join('|',
        Target.StableKey,
        Current?.StableKey ?? "MISSING",
        CompanionDevelopmentText.EnumKey(State),
        NumericGap.HasValue
            ? CompanionDevelopmentText.Number(NumericGap.Value)
            : "NONE",
        string.Join("||", Evidence.Select(item => item.StableKey)),
        string.Join("||", Limitations.Select(item => item.StableKey)));
}

public sealed class CompanionDevelopmentGapAnalysis
{
    internal CompanionDevelopmentGapAnalysis(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentObjective objective,
        IEnumerable<CompanionCapabilityGap> gaps,
        IEnumerable<CompanionDevelopmentLimitation> limitations)
    {
        Baseline = baseline ?? throw new ArgumentNullException(nameof(baseline));
        Objective = objective ?? throw new ArgumentNullException(nameof(objective));
        Gaps = CompanionDevelopmentCollections.CopyUnique(
            gaps,
            item => item.Target.Capability.StableKey,
            "capability gap",
            nameof(gaps),
            requireNonEmpty: true);
        if (Gaps.Length != objective.Targets.Length
            || Gaps.Any(gap => objective.Targets.All(target =>
                target.Capability != gap.Target.Capability)))
        {
            throw new ArgumentException(
                "A gap analysis must contain exactly one gap for every objective target.",
                nameof(gaps));
        }

        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.Identity,
            "analysis limitation",
            nameof(limitations));
        Fingerprint = CreateFingerprint();
    }

    public CompanionDevelopmentBaseline Baseline { get; }

    public CompanionDevelopmentObjective Objective { get; }

    public ImmutableArray<CompanionCapabilityGap> Gaps { get; }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    public string Fingerprint { get; }

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_GAP_ANALYSIS|1\n")
            .Append(Baseline.Fingerprint)
            .Append('\n')
            .Append(Objective.Fingerprint)
            .Append('\n');
        foreach (var gap in Gaps)
        {
            canonical.Append("GAP|").Append(gap.StableKey).Append('\n');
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

public static class CompanionDevelopmentGapAnalyzer
{
    public static CompanionDevelopmentGapAnalysis Analyze(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentObjective objective)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(objective);
        var supported = objective.Supports(baseline.SourceVersions);
        var gaps = objective.Targets.Select(target => Evaluate(
            baseline,
            target,
            objective.Limitations,
            supported));
        return new CompanionDevelopmentGapAnalysis(
            baseline,
            objective,
            gaps,
            objective.Limitations);
    }

    private static CompanionCapabilityGap Evaluate(
        CompanionDevelopmentBaseline baseline,
        CompanionCapabilityTarget target,
        IEnumerable<CompanionDevelopmentLimitation> objectiveLimitations,
        bool supported)
    {
        var current = baseline.FindFact(target.Capability);
        var evidence = target.Evidence;
        if (!supported)
        {
            return Gap(
                target,
                current,
                CompanionCapabilityGapState.UnsupportedTarget,
                null,
                evidence,
                objectiveLimitations,
                new CompanionDevelopmentLimitation(
                    "OBJECTIVE_SOURCE_VERSION_UNSUPPORTED",
                    CompanionDevelopmentLimitationKind.SourceVersionUnsupported));
        }

        if (target.Kind == CompanionCapabilityTargetKind.Unsupported)
        {
            return Gap(
                target,
                current,
                CompanionCapabilityGapState.UnsupportedTarget,
                null,
                evidence,
                objectiveLimitations,
                target.Limitation!);
        }

        if (current?.SourceFact is null
            || current.EvidenceState is CandidateEvidenceState.Incomplete
                or CandidateEvidenceState.Unsupported)
        {
            return Gap(
                target,
                current,
                CompanionCapabilityGapState.CurrentUnavailable,
                null,
                evidence,
                objectiveLimitations,
                new CompanionDevelopmentLimitation(
                    "CURRENT_CAPABILITY_UNAVAILABLE",
                    CompanionDevelopmentLimitationKind.CurrentEvidenceUnavailable));
        }

        if (current.EvidenceState == CandidateEvidenceState.Stale)
        {
            return Gap(
                target,
                current,
                CompanionCapabilityGapState.CurrentStale,
                null,
                evidence,
                objectiveLimitations,
                new CompanionDevelopmentLimitation(
                    "CURRENT_CAPABILITY_STALE",
                    CompanionDevelopmentLimitationKind.CurrentEvidenceStale));
        }

        if (current.EvidenceState == CandidateEvidenceState.Conflicting)
        {
            return Gap(
                target,
                current,
                CompanionCapabilityGapState.CurrentConflicting,
                null,
                evidence,
                objectiveLimitations,
                new CompanionDevelopmentLimitation(
                    "CURRENT_CAPABILITY_CONFLICTING",
                    CompanionDevelopmentLimitationKind.CurrentEvidenceConflicting));
        }

        if (!current.ConfirmedNumericValue.HasValue)
        {
            return Gap(
                target,
                current,
                CompanionCapabilityGapState.NonComparable,
                null,
                evidence,
                objectiveLimitations,
                new CompanionDevelopmentLimitation(
                    "CURRENT_CAPABILITY_NOT_NUMERIC",
                    CompanionDevelopmentLimitationKind.NonComparableTarget));
        }

        var value = current.ConfirmedNumericValue.Value;
        return target.Kind switch
        {
            CompanionCapabilityTargetKind.Minimum => value >= target.MinimumValue
                ? Gap(
                    target,
                    current,
                    CompanionCapabilityGapState.Satisfied,
                    null,
                    evidence,
                    objectiveLimitations)
                : Gap(
                    target,
                    current,
                    CompanionCapabilityGapState.PositiveGap,
                    (int)target.MinimumValue!.Value - value,
                    evidence,
                    objectiveLimitations),
            CompanionCapabilityTargetKind.Exact when value == target.ExactValue =>
                Gap(
                    target,
                    current,
                    CompanionCapabilityGapState.Satisfied,
                    null,
                    evidence,
                    objectiveLimitations),
            CompanionCapabilityTargetKind.Exact when value < target.ExactValue =>
                Gap(
                    target,
                    current,
                    CompanionCapabilityGapState.PositiveGap,
                    (int)target.ExactValue!.Value - value,
                    evidence,
                    objectiveLimitations),
            CompanionCapabilityTargetKind.Range
                when value >= target.MinimumValue
                    && value <= target.MaximumValue =>
                Gap(
                    target,
                    current,
                    CompanionCapabilityGapState.Satisfied,
                    null,
                    evidence,
                    objectiveLimitations),
            CompanionCapabilityTargetKind.Range
                when value < target.MinimumValue =>
                Gap(
                    target,
                    current,
                    CompanionCapabilityGapState.PositiveGap,
                    (int)target.MinimumValue!.Value - value,
                    evidence,
                    objectiveLimitations),
            _ => Gap(
                target,
                current,
                CompanionCapabilityGapState.NonComparable,
                null,
                evidence,
                objectiveLimitations,
                new CompanionDevelopmentLimitation(
                    "TARGET_NOT_NUMERICALLY_COMPARABLE",
                    CompanionDevelopmentLimitationKind.NonComparableTarget))
        };
    }

    private static CompanionCapabilityGap Gap(
        CompanionCapabilityTarget target,
        CompanionDevelopmentBaselineFact? current,
        CompanionCapabilityGapState state,
        int? numericGap,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> objectiveLimitations,
        params CompanionDevelopmentLimitation[] additionalLimitations) => new(
        target,
        current,
        state,
        numericGap,
        evidence,
        objectiveLimitations.Concat(additionalLimitations));
}
