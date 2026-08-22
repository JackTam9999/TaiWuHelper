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
        IEnumerable<string>? evidenceReferences = null,
        CompleteLoadoutHardGateKind? gateKind = null,
        CompleteLoadoutFeasibilityLimitationKind? limitationKind = null,
        string? limitationCode = null,
        IEnumerable<int>? affectedReferenceSkillIds = null)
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
        if (gateKind.HasValue)
        {
            _ = CompleteLoadoutText.Defined(gateKind.Value, nameof(gateKind));
        }

        GateKind = gateKind;
        LimitationKind = limitationKind.HasValue
            ? CompleteLoadoutText.Defined(
                limitationKind.Value,
                nameof(limitationKind))
            : DefaultLimitation(Status);
        LimitationCode = limitationCode is null
            ? LimitationKind == CompleteLoadoutFeasibilityLimitationKind.None
                ? null
                : Code
            : CompleteLoadoutText.Code(
                limitationCode,
                nameof(limitationCode));
        if ((LimitationKind == CompleteLoadoutFeasibilityLimitationKind.None)
            != (LimitationCode is null))
        {
            throw new ArgumentException(
                "A typed feasibility limitation requires both a kind and code.",
                nameof(limitationCode));
        }

        var affected = (affectedReferenceSkillIds ?? [])
            .Select(value => (int?)value)
            .Append(referenceSkillId)
            .Where(value => value.HasValue)
            .Select(value => value!.Value)
            .ToImmutableArray();
        if (affected.Any(value => value < 0)
            || affected.Distinct().Count() != affected.Length)
        {
            throw new ArgumentException(
                "Affected reference skill identities must be unique and non-negative.",
                nameof(affectedReferenceSkillIds));
        }

        AffectedReferenceSkillIds = [.. affected.Order()];
        EvidenceReferences = CompleteLoadoutText.Evidence(
            evidenceReferences,
            nameof(evidenceReferences));
    }

    public string Code { get; }

    public CompleteLoadoutFeasibilityStatus Status { get; }

    public SkillCategory? Category { get; }

    public int? ReferenceSkillId { get; }

    public CompleteLoadoutHardGateKind? GateKind { get; }

    public CompleteLoadoutFeasibilityLimitationKind LimitationKind { get; }

    public string? LimitationCode { get; }

    public ImmutableArray<int> AffectedReferenceSkillIds { get; }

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
        GateKind.HasValue
            ? CompleteLoadoutText.EnumKey(GateKind.Value)
            : "NO_GATE",
        CompleteLoadoutText.EnumKey(LimitationKind),
        LimitationCode ?? "NO_LIMITATION",
        string.Join(",", AffectedReferenceSkillIds.Select(
            CompleteLoadoutText.Number)),
        string.Join("||", EvidenceReferences));

    internal string IdentityKey => string.Join(':',
        Code,
        Category.HasValue
            ? CompleteLoadoutText.EnumKey(Category.Value)
            : "NO_CATEGORY",
        ReferenceSkillId.HasValue
            ? CompleteLoadoutText.Number(ReferenceSkillId.Value)
            : "NO_SKILL",
        GateKind.HasValue
            ? CompleteLoadoutText.EnumKey(GateKind.Value)
            : "NO_GATE",
        string.Join(",", AffectedReferenceSkillIds.Select(
            CompleteLoadoutText.Number)));

    private static CompleteLoadoutFeasibilityLimitationKind DefaultLimitation(
        CompleteLoadoutFeasibilityStatus status) => status switch
        {
            CompleteLoadoutFeasibilityStatus.Satisfied =>
                CompleteLoadoutFeasibilityLimitationKind.None,
            CompleteLoadoutFeasibilityStatus.Unsatisfied =>
                CompleteLoadoutFeasibilityLimitationKind.CurrentState,
            CompleteLoadoutFeasibilityStatus.Unknown =>
                CompleteLoadoutFeasibilityLimitationKind.MissingEvidence,
            CompleteLoadoutFeasibilityStatus.Unsupported =>
                CompleteLoadoutFeasibilityLimitationKind.UnsupportedEvidence,
            CompleteLoadoutFeasibilityStatus.Conflicting =>
                CompleteLoadoutFeasibilityLimitationKind.ConflictingEvidence,
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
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
