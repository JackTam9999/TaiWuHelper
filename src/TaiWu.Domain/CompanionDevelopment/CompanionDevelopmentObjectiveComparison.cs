using System.Collections.Immutable;
using System.Text;

namespace TaiWu.Domain.CompanionDevelopment;

public enum CompanionDevelopmentConflictKind
{
    Capability = 0,
    Resource = 1,
    Phase = 2,
    Priority = 3
}

public sealed class CompanionDevelopmentObjectiveConflict
{
    public CompanionDevelopmentObjectiveConflict(
        CompanionDevelopmentConflictKind kind,
        CompanionDevelopmentObjective firstObjective,
        CompanionDevelopmentObjective secondObjective,
        string subjectIdentity,
        string firstRequirementIdentity,
        string secondRequirementIdentity,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> limitations)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown companion-development conflict kind.");
        }

        FirstObjective = firstObjective
            ?? throw new ArgumentNullException(nameof(firstObjective));
        SecondObjective = secondObjective
            ?? throw new ArgumentNullException(nameof(secondObjective));
        if (string.Equals(
            firstObjective.Fingerprint,
            secondObjective.Fingerprint,
            StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "A development conflict requires two different objectives.");
        }

        Kind = kind;
        SubjectIdentity = CompanionDevelopmentText.Stable(
            subjectIdentity,
            nameof(subjectIdentity));
        FirstRequirementIdentity = CompanionDevelopmentText.Stable(
            firstRequirementIdentity,
            nameof(firstRequirementIdentity));
        SecondRequirementIdentity = CompanionDevelopmentText.Stable(
            secondRequirementIdentity,
            nameof(secondRequirementIdentity));
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "conflict evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.Identity,
            "conflict limitation",
            nameof(limitations),
            requireNonEmpty: true);
    }

    public CompanionDevelopmentConflictKind Kind { get; }

    public CompanionDevelopmentObjective FirstObjective { get; }

    public CompanionDevelopmentObjective SecondObjective { get; }

    public string SubjectIdentity { get; }

    public string FirstRequirementIdentity { get; }

    public string SecondRequirementIdentity { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    internal bool References(
        CompanionDevelopmentObjective first,
        CompanionDevelopmentObjective second) =>
        new[] { FirstObjective.Fingerprint, SecondObjective.Fingerprint }
            .Order(StringComparer.Ordinal)
            .SequenceEqual(
                new[] { first.Fingerprint, second.Fingerprint }
                    .Order(StringComparer.Ordinal),
                StringComparer.Ordinal);

    internal string StableKey
    {
        get
        {
            var requirements = new[]
                {
                    $"{FirstObjective.Fingerprint}~{FirstRequirementIdentity}",
                    $"{SecondObjective.Fingerprint}~{SecondRequirementIdentity}"
                }
                .Order(StringComparer.Ordinal);
            return string.Join('|',
                CompanionDevelopmentText.EnumKey(Kind),
                SubjectIdentity,
                string.Join("~~", requirements),
                string.Join("||", Evidence.Select(item => item.StableKey)),
                string.Join("||", Limitations.Select(item => item.StableKey)));
        }
    }
}

public enum CompanionDevelopmentObjectiveComparisonOutcome
{
    Compatible = 0,
    Conflict = 1
}

public sealed class CompanionDevelopmentObjectiveComparison
{
    internal CompanionDevelopmentObjectiveComparison(
        CompanionDevelopmentObjective first,
        CompanionDevelopmentObjective second,
        IEnumerable<CompanionDevelopmentObjectiveConflict> conflicts)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        if (string.Equals(
            first.Fingerprint,
            second.Fingerprint,
            StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Objective comparison requires two different semantic objectives.");
        }

        var objectives = new[] { first, second }
            .OrderBy(item => item.Fingerprint, StringComparer.Ordinal)
            .ToArray();
        First = objectives[0];
        Second = objectives[1];
        Conflicts = CompanionDevelopmentCollections.CopyUnique(
            conflicts,
            item => item.StableKey,
            "objective conflict",
            nameof(conflicts));
        if (Conflicts.Any(item => !item.References(First, Second)))
        {
            throw new ArgumentException(
                "Every conflict must reference the compared objective pair.",
                nameof(conflicts));
        }

        Outcome = Conflicts.IsEmpty
            ? CompanionDevelopmentObjectiveComparisonOutcome.Compatible
            : CompanionDevelopmentObjectiveComparisonOutcome.Conflict;
        Fingerprint = CreateFingerprint();
    }

    public CompanionDevelopmentObjective First { get; }

    public CompanionDevelopmentObjective Second { get; }

    public CompanionDevelopmentObjectiveComparisonOutcome Outcome { get; }

    public ImmutableArray<CompanionDevelopmentObjectiveConflict> Conflicts
    {
        get;
    }

    public string Fingerprint { get; }

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_OBJECTIVE_COMPARISON|1\n")
            .Append(First.Fingerprint)
            .Append('\n')
            .Append(Second.Fingerprint)
            .Append('\n')
            .Append(CompanionDevelopmentText.EnumKey(Outcome))
            .Append('\n');
        foreach (var conflict in Conflicts)
        {
            canonical.Append("CONFLICT|").Append(conflict.StableKey).Append('\n');
        }

        return CompanionDevelopmentText.Fingerprint(canonical.ToString());
    }
}

public static class CompanionDevelopmentObjectiveComparer
{
    public static CompanionDevelopmentObjectiveComparison Compare(
        CompanionDevelopmentObjective first,
        CompanionDevelopmentObjective second,
        IEnumerable<CompanionDevelopmentObjectiveConflict>? explicitConflicts = null)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        var conflicts = new List<CompanionDevelopmentObjectiveConflict>();
        conflicts.AddRange(TargetConflicts(first, second));
        conflicts.AddRange(PreferenceConflicts(first, second));
        conflicts.AddRange(explicitConflicts ?? []);
        return new CompanionDevelopmentObjectiveComparison(first, second, conflicts);
    }

    private static IEnumerable<CompanionDevelopmentObjectiveConflict>
        TargetConflicts(
            CompanionDevelopmentObjective first,
            CompanionDevelopmentObjective second)
    {
        foreach (var firstTarget in first.Targets)
        {
            var secondTarget = second.Targets.SingleOrDefault(item =>
                item.Capability == firstTarget.Capability);
            if (secondTarget is null || Compatible(firstTarget, secondTarget))
            {
                continue;
            }

            yield return Conflict(
                CompanionDevelopmentConflictKind.Capability,
                first,
                second,
                firstTarget.Capability.StableKey,
                CompanionDevelopmentText.Fingerprint(firstTarget.StableKey),
                CompanionDevelopmentText.Fingerprint(secondTarget.StableKey),
                firstTarget.Evidence.Concat(secondTarget.Evidence),
                "OBJECTIVE_CAPABILITY_TARGETS_CONFLICT");
        }
    }

    private static IEnumerable<CompanionDevelopmentObjectiveConflict>
        PreferenceConflicts(
            CompanionDevelopmentObjective first,
            CompanionDevelopmentObjective second)
    {
        foreach (var firstPreference in first.Preferences)
        {
            var secondPreference = second.Preferences.SingleOrDefault(item =>
                item.Kind == firstPreference.Kind
                && string.Equals(
                    item.SubjectIdentity,
                    firstPreference.SubjectIdentity,
                    StringComparison.Ordinal));
            if (secondPreference is null
                || string.Equals(
                    firstPreference.PreferredValueIdentity,
                    secondPreference.PreferredValueIdentity,
                    StringComparison.Ordinal))
            {
                continue;
            }

            var kind = firstPreference.Kind switch
            {
                CompanionDevelopmentPreferenceKind.ResourcePreference =>
                    CompanionDevelopmentConflictKind.Resource,
                CompanionDevelopmentPreferenceKind.PhasePreference =>
                    CompanionDevelopmentConflictKind.Phase,
                _ => CompanionDevelopmentConflictKind.Priority
            };
            yield return Conflict(
                kind,
                first,
                second,
                firstPreference.SubjectIdentity,
                firstPreference.PreferredValueIdentity,
                secondPreference.PreferredValueIdentity,
                firstPreference.Evidence.Concat(secondPreference.Evidence),
                "OBJECTIVE_PREFERENCES_CONFLICT");
        }
    }

    private static bool Compatible(
        CompanionCapabilityTarget first,
        CompanionCapabilityTarget second)
    {
        if (first.Kind == CompanionCapabilityTargetKind.Unsupported
            || second.Kind == CompanionCapabilityTargetKind.Unsupported)
        {
            return true;
        }

        if (first.Kind == CompanionCapabilityTargetKind.Categorical
            || second.Kind == CompanionCapabilityTargetKind.Categorical)
        {
            return first.Kind == second.Kind
                && string.Equals(
                    first.CategoricalValue,
                    second.CategoricalValue,
                    StringComparison.Ordinal);
        }

        var firstRange = NumericRange(first);
        var secondRange = NumericRange(second);
        return firstRange.Minimum <= secondRange.Maximum
            && secondRange.Minimum <= firstRange.Maximum;
    }

    private static (short Minimum, short Maximum) NumericRange(
        CompanionCapabilityTarget target) => target.Kind switch
        {
            CompanionCapabilityTargetKind.Exact =>
                (target.ExactValue!.Value, target.ExactValue.Value),
            CompanionCapabilityTargetKind.Minimum =>
                (target.MinimumValue!.Value, short.MaxValue),
            CompanionCapabilityTargetKind.Range =>
                (target.MinimumValue!.Value, target.MaximumValue!.Value),
            _ => throw new InvalidOperationException(
                "Only numeric targets have a numeric range.")
        };

    private static CompanionDevelopmentObjectiveConflict Conflict(
        CompanionDevelopmentConflictKind kind,
        CompanionDevelopmentObjective first,
        CompanionDevelopmentObjective second,
        string subject,
        string firstRequirement,
        string secondRequirement,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        string limitationIdentity) => new(
        kind,
        first,
        second,
        subject,
        firstRequirement,
        secondRequirement,
        evidence
            .GroupBy(item => item.StableKey, StringComparer.Ordinal)
            .Select(group => group.First()),
        [new CompanionDevelopmentLimitation(
            limitationIdentity,
            CompanionDevelopmentLimitationKind.NonComparableTarget)]);
}
