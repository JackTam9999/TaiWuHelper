using System.Collections.Immutable;

namespace TaiWu.Domain.CompanionDevelopment;

public enum CompanionDevelopmentEvidenceSourceKind
{
    ConfiguredSave = 0,
    InstalledGameData = 1,
    HelperRule = 2,
    EvidenceReport = 3,
    ManualObservation = 4
}

public sealed record CompanionDevelopmentEvidenceReference
{
    public CompanionDevelopmentEvidenceReference(
        string identity,
        CompanionDevelopmentEvidenceSourceKind sourceKind,
        string sourceIdentity,
        string sourceVersion,
        string revisionIdentity)
    {
        if (!Enum.IsDefined(sourceKind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(sourceKind),
                sourceKind,
                "Unknown development evidence source kind.");
        }

        Identity = CompanionDevelopmentText.Stable(identity, nameof(identity));
        SourceKind = sourceKind;
        SourceIdentity = CompanionDevelopmentText.Stable(
            sourceIdentity,
            nameof(sourceIdentity));
        SourceVersion = CompanionDevelopmentText.Stable(
            sourceVersion,
            nameof(sourceVersion));
        RevisionIdentity = CompanionDevelopmentText.Stable(
            revisionIdentity,
            nameof(revisionIdentity));
    }

    public string Identity { get; }

    public CompanionDevelopmentEvidenceSourceKind SourceKind { get; }

    public string SourceIdentity { get; }

    public string SourceVersion { get; }

    public string RevisionIdentity { get; }

    internal string StableKey => string.Join('|',
        Identity,
        CompanionDevelopmentText.EnumKey(SourceKind),
        SourceIdentity,
        SourceVersion,
        RevisionIdentity);
}

public enum CompanionDevelopmentLimitationKind
{
    ReachabilityUnknown = 0,
    OpportunityUnavailable = 1,
    LiveModifierUnavailable = 2,
    SourceVersionUnsupported = 3,
    CurrentEvidenceUnavailable = 4,
    CurrentEvidenceStale = 5,
    CurrentEvidenceConflicting = 6,
    NonComparableTarget = 7,
    RegistryVersionUnsupported = 8,
    OpportunityUnsupported = 9,
    RequirementUnsatisfied = 10,
    RequirementUnknown = 11,
    RequirementConflicting = 12,
    RequirementUnsupported = 13,
    FuturePrerequisite = 14,
    CandidateBoundReached = 15,
    PlanCancelled = 16,
    PlanBounded = 17,
    PlanBlocked = 18,
    ManualConfirmationRequired = 19,
    PlanUnavailable = 20
}

public sealed record CompanionDevelopmentLimitation
{
    public CompanionDevelopmentLimitation(
        string identity,
        CompanionDevelopmentLimitationKind kind)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown development limitation kind.");
        }

        Identity = CompanionDevelopmentText.Stable(identity, nameof(identity));
        Kind = kind;
    }

    public string Identity { get; }

    public CompanionDevelopmentLimitationKind Kind { get; }

    internal string StableKey =>
        $"{Identity}|{CompanionDevelopmentText.EnumKey(Kind)}";
}

internal static class CompanionDevelopmentCollections
{
    public static ImmutableArray<T> CopyUnique<T>(
        IEnumerable<T> values,
        Func<T, string> stableKey,
        string itemName,
        string parameterName,
        bool requireNonEmpty = false,
        Func<T, string>? uniqueKey = null)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(values, parameterName);
        var copied = values.ToImmutableArray();
        if (copied.Any(item => item is null)
            || requireNonEmpty && copied.IsEmpty)
        {
            throw new ArgumentException(
                $"Development {itemName} values cannot be null"
                + (requireNonEmpty ? " or empty." : "."),
                parameterName);
        }

        if (copied.GroupBy(uniqueKey ?? stableKey, StringComparer.Ordinal)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                $"Development {itemName} values cannot contain duplicates.",
                parameterName);
        }

        return [.. copied.OrderBy(stableKey, StringComparer.Ordinal)];
    }
}
