using System.Collections.Immutable;
using TaiWu.Domain.CombatSnapshots;

namespace TaiWu.Domain.CompleteLoadouts;

public sealed record CompleteLoadoutFeasibilityFact
{
    public CompleteLoadoutFeasibilityFact(
        string code,
        CompleteLoadoutFeasibilityStatus status,
        SkillCategory? category = null,
        int? referenceSkillId = null,
        IEnumerable<string>? evidenceReferences = null)
    {
        Code = CompleteLoadoutText.Code(code, nameof(code));
        Status = CompleteLoadoutText.Defined(status, nameof(status));
        if (category.HasValue)
        {
            _ = CompleteLoadoutText.Defined(category.Value, nameof(category));
        }

        if (referenceSkillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(referenceSkillId));
        }

        Category = category;
        ReferenceSkillId = referenceSkillId;
        EvidenceReferences = CompleteLoadoutText.Evidence(
            evidenceReferences,
            nameof(evidenceReferences));
    }

    public string Code { get; }

    public CompleteLoadoutFeasibilityStatus Status { get; }

    public SkillCategory? Category { get; }

    public int? ReferenceSkillId { get; }

    public ImmutableArray<string> EvidenceReferences { get; }

    internal string StableKey => string.Join('|',
        Code,
        CompleteLoadoutText.EnumKey(Status),
        Category.HasValue
            ? CompleteLoadoutText.EnumKey(Category.Value)
            : "NO_CATEGORY",
        ReferenceSkillId.HasValue
            ? CompleteLoadoutText.Number(ReferenceSkillId.Value)
            : "NO_SKILL",
        string.Join("||", EvidenceReferences));

    internal string IdentityKey => string.Join(':',
        Code,
        Category.HasValue
            ? CompleteLoadoutText.EnumKey(Category.Value)
            : "NO_CATEGORY",
        ReferenceSkillId.HasValue
            ? CompleteLoadoutText.Number(ReferenceSkillId.Value)
            : "NO_SKILL");
}

public sealed record CompleteLoadoutReferenceFeasibility
{
    public CompleteLoadoutReferenceFeasibility(
        string referenceFingerprint,
        IEnumerable<CompleteLoadoutFeasibilityFact> facts)
    {
        ReferenceFingerprint = CompleteLoadoutText.ValidateFingerprint(
            referenceFingerprint,
            nameof(referenceFingerprint));
        Facts = CompleteLoadoutText.CopyUnique(
            facts,
            item => item.IdentityKey,
            "feasibility fact",
            nameof(facts));
        if (Facts.IsEmpty)
        {
            throw new ArgumentException(
                "Exact-reference feasibility requires at least one fact.",
                nameof(facts));
        }

        OverallStatus = ResolveOverallStatus(Facts);
        Fingerprint = CompleteLoadoutText.Fingerprint(SemanticKey);
    }

    public string ReferenceFingerprint { get; }

    public ImmutableArray<CompleteLoadoutFeasibilityFact> Facts { get; }

    public CompleteLoadoutFeasibilityStatus OverallStatus { get; }

    public string Fingerprint { get; }

    public bool Equals(CompleteLoadoutReferenceFeasibility? other) =>
        other is not null
        && string.Equals(
            Fingerprint,
            other.Fingerprint,
            StringComparison.Ordinal);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Fingerprint);

    internal string SemanticKey => string.Join('\n',
        "COMPLETE_LOADOUT_FEASIBILITY_V1",
        ReferenceFingerprint,
        CompleteLoadoutText.EnumKey(OverallStatus),
        string.Join("\n", Facts.Select(item => item.StableKey)));

    private static CompleteLoadoutFeasibilityStatus ResolveOverallStatus(
        IEnumerable<CompleteLoadoutFeasibilityFact> facts)
    {
        var statuses = facts.Select(item => item.Status).ToHashSet();
        if (statuses.Contains(CompleteLoadoutFeasibilityStatus.Conflicting))
        {
            return CompleteLoadoutFeasibilityStatus.Conflicting;
        }

        if (statuses.Contains(CompleteLoadoutFeasibilityStatus.Unsupported))
        {
            return CompleteLoadoutFeasibilityStatus.Unsupported;
        }

        if (statuses.Contains(CompleteLoadoutFeasibilityStatus.Unknown))
        {
            return CompleteLoadoutFeasibilityStatus.Unknown;
        }

        if (statuses.Contains(CompleteLoadoutFeasibilityStatus.Unsatisfied))
        {
            return CompleteLoadoutFeasibilityStatus.Unsatisfied;
        }

        return CompleteLoadoutFeasibilityStatus.Satisfied;
    }
}
