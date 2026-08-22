using System.Collections.Immutable;
using TaiWu.Domain.CombatSnapshots;

namespace TaiWu.Domain.CompleteLoadouts;

public sealed record CompleteLoadoutDeviation
{
    private CompleteLoadoutDeviation(
        CompleteLoadoutDeviationKind kind,
        string reasonCode,
        SkillCategory? category,
        CompleteLoadoutReferenceItem? referenceItem,
        CompleteLoadoutSelectedSkill? selectedSkill,
        CompleteLoadoutBudgetTarget? expectedBudget,
        SlotBudget? selectedBudget,
        CompleteLoadoutUniversalTarget? expectedUniversal,
        GenericSlotAllocation? selectedUniversal,
        CompleteLoadoutFeasibilityStatus? unresolvedStatus,
        IEnumerable<string>? evidenceReferences)
    {
        Kind = CompleteLoadoutText.Defined(kind, nameof(kind));
        ReasonCode = CompleteLoadoutText.Code(
            reasonCode,
            nameof(reasonCode));
        if (category.HasValue)
        {
            _ = CompleteLoadoutText.Defined(category.Value, nameof(category));
        }

        Category = category;
        ReferenceItem = referenceItem;
        SelectedSkill = selectedSkill;
        ExpectedBudget = expectedBudget;
        SelectedBudget = selectedBudget;
        ExpectedUniversal = expectedUniversal;
        SelectedUniversal = selectedUniversal;
        UnresolvedStatus = unresolvedStatus;
        EvidenceReferences = CompleteLoadoutText.Evidence(
            evidenceReferences,
            nameof(evidenceReferences));
    }

    public CompleteLoadoutDeviationKind Kind { get; }

    public string ReasonCode { get; }

    public SkillCategory? Category { get; }

    public CompleteLoadoutReferenceItem? ReferenceItem { get; }

    public CompleteLoadoutSelectedSkill? SelectedSkill { get; }

    public CompleteLoadoutBudgetTarget? ExpectedBudget { get; }

    public SlotBudget? SelectedBudget { get; }

    public CompleteLoadoutUniversalTarget? ExpectedUniversal { get; }

    public GenericSlotAllocation? SelectedUniversal { get; }

    public CompleteLoadoutFeasibilityStatus? UnresolvedStatus { get; }

    public ImmutableArray<string> EvidenceReferences { get; }

    public bool Equals(CompleteLoadoutDeviation? other) =>
        other is not null
        && string.Equals(
            StableKey,
            other.StableKey,
            StringComparison.Ordinal);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(StableKey);

    public static CompleteLoadoutDeviation ExactMatch(
        CompleteLoadoutReferenceItem referenceItem,
        CompleteLoadoutSelectedSkill selectedSkill,
        IEnumerable<string>? evidenceReferences = null)
    {
        ValidateSameIdentity(referenceItem, selectedSkill);
        if (!referenceItem.Direction.Matches(selectedSkill.Direction)
            || referenceItem.EffectiveCost.State
                == CompleteLoadoutEffectiveCostState.Known
            && referenceItem.EffectiveCost.Value != selectedSkill.EffectiveCost)
        {
            throw new ArgumentException(
                "An exact match must satisfy direction and known cost expectations.");
        }

        return Item(
            CompleteLoadoutDeviationKind.ExactMatch,
            "EXACT_MATCH",
            referenceItem,
            selectedSkill,
            evidenceReferences);
    }

    public static CompleteLoadoutDeviation DirectionChange(
        CompleteLoadoutReferenceItem referenceItem,
        CompleteLoadoutSelectedSkill selectedSkill,
        string reasonCode,
        IEnumerable<string>? evidenceReferences = null)
    {
        ValidateSameIdentity(referenceItem, selectedSkill);
        if (referenceItem.Direction.State
                != CompleteLoadoutDirectionRequirementState.Exact
            || referenceItem.Direction.Matches(selectedSkill.Direction))
        {
            throw new ArgumentException(
                "A direction change requires a different exact direction.");
        }

        return Item(
            CompleteLoadoutDeviationKind.DirectionChange,
            reasonCode,
            referenceItem,
            selectedSkill,
            evidenceReferences);
    }

    public static CompleteLoadoutDeviation Replacement(
        CompleteLoadoutReferenceItem referenceItem,
        CompleteLoadoutSelectedSkill selectedSkill,
        string reasonCode,
        IEnumerable<string>? evidenceReferences = null)
    {
        ArgumentNullException.ThrowIfNull(referenceItem);
        ArgumentNullException.ThrowIfNull(selectedSkill);
        if (referenceItem.Category != selectedSkill.Category
            || referenceItem.SkillId == selectedSkill.SkillId)
        {
            throw new ArgumentException(
                "A replacement requires different skills in the same category.");
        }

        return Item(
            CompleteLoadoutDeviationKind.Replacement,
            reasonCode,
            referenceItem,
            selectedSkill,
            evidenceReferences);
    }

    public static CompleteLoadoutDeviation Omission(
        CompleteLoadoutReferenceItem referenceItem,
        string reasonCode,
        IEnumerable<string>? evidenceReferences = null)
    {
        ArgumentNullException.ThrowIfNull(referenceItem);
        return new CompleteLoadoutDeviation(
            CompleteLoadoutDeviationKind.Omission,
            reasonCode,
            referenceItem.Category,
            referenceItem,
            null,
            null,
            null,
            null,
            null,
            null,
            evidenceReferences);
    }

    public static CompleteLoadoutDeviation SelectedExtra(
        CompleteLoadoutSelectedSkill selectedSkill,
        string reasonCode,
        IEnumerable<string>? evidenceReferences = null)
    {
        ArgumentNullException.ThrowIfNull(selectedSkill);
        return new CompleteLoadoutDeviation(
            CompleteLoadoutDeviationKind.SelectedExtra,
            reasonCode,
            selectedSkill.Category,
            null,
            selectedSkill,
            null,
            null,
            null,
            null,
            null,
            evidenceReferences);
    }

    public static CompleteLoadoutDeviation EffectiveCostChange(
        CompleteLoadoutReferenceItem referenceItem,
        CompleteLoadoutSelectedSkill selectedSkill,
        string reasonCode,
        IEnumerable<string>? evidenceReferences = null)
    {
        ValidateSameIdentity(referenceItem, selectedSkill);
        if (referenceItem.EffectiveCost.State
                != CompleteLoadoutEffectiveCostState.Known
            || referenceItem.EffectiveCost.Value == selectedSkill.EffectiveCost)
        {
            throw new ArgumentException(
                "An effective-cost change requires a different known expected cost.");
        }

        return Item(
            CompleteLoadoutDeviationKind.EffectiveCostChange,
            reasonCode,
            referenceItem,
            selectedSkill,
            evidenceReferences);
    }

    public static CompleteLoadoutDeviation UniversalAllocationChange(
        CompleteLoadoutUniversalTarget expected,
        GenericSlotAllocation selected,
        string reasonCode,
        IEnumerable<string>? evidenceReferences = null)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(selected);
        if (expected.State != CompleteLoadoutUniversalTargetState.Known
            || expected.Allocation == selected)
        {
            throw new ArgumentException(
                "A universal-allocation change requires different known allocations.");
        }

        return new CompleteLoadoutDeviation(
            CompleteLoadoutDeviationKind.UniversalAllocationChange,
            reasonCode,
            null,
            null,
            null,
            null,
            null,
            expected,
            selected,
            null,
            evidenceReferences);
    }

    public static CompleteLoadoutDeviation CategoryCapacityChange(
        SkillCategory category,
        CompleteLoadoutBudgetTarget expected,
        SlotBudget selected,
        string reasonCode,
        IEnumerable<string>? evidenceReferences = null)
    {
        _ = CompleteLoadoutText.Defined(category, nameof(category));
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(selected);
        if (selected.Category != category
            || !selected.Used.IsAvailable
            || expected.State != CompleteLoadoutBudgetTargetState.Known
            || expected.Used == selected.Used.Value
                && expected.Capacity == selected.Capacity)
        {
            throw new ArgumentException(
                "A category-capacity change requires different known budgets.");
        }

        return new CompleteLoadoutDeviation(
            CompleteLoadoutDeviationKind.CategoryCapacityChange,
            reasonCode,
            category,
            null,
            null,
            expected,
            selected,
            null,
            null,
            null,
            evidenceReferences);
    }

    public static CompleteLoadoutDeviation UnresolvedEvidence(
        CompleteLoadoutFeasibilityStatus status,
        string reasonCode,
        SkillCategory? category = null,
        CompleteLoadoutReferenceItem? referenceItem = null,
        IEnumerable<string>? evidenceReferences = null)
    {
        _ = CompleteLoadoutText.Defined(status, nameof(status));
        if (status is not CompleteLoadoutFeasibilityStatus.Unknown
            and not CompleteLoadoutFeasibilityStatus.Unsupported
            and not CompleteLoadoutFeasibilityStatus.Conflicting)
        {
            throw new ArgumentException(
                "An unresolved deviation requires unknown, unsupported, or conflicting evidence.",
                nameof(status));
        }

        if (category.HasValue)
        {
            _ = CompleteLoadoutText.Defined(category.Value, nameof(category));
        }

        if (referenceItem is not null
            && category.HasValue
            && referenceItem.Category != category)
        {
            throw new ArgumentException(
                "An unresolved reference item must match its category.",
                nameof(referenceItem));
        }

        return new CompleteLoadoutDeviation(
            CompleteLoadoutDeviationKind.UnresolvedEvidence,
            reasonCode,
            category ?? referenceItem?.Category,
            referenceItem,
            null,
            null,
            null,
            null,
            null,
            status,
            evidenceReferences);
    }

    internal string IdentityKey => string.Join(':',
        CompleteLoadoutText.EnumKey(Kind),
        ReasonCode,
        Category.HasValue
            ? CompleteLoadoutText.EnumKey(Category.Value)
            : "NO_CATEGORY",
        ReferenceItem is null
            ? "NO_REFERENCE_SKILL"
            : CompleteLoadoutText.Number(ReferenceItem.SkillId),
        SelectedSkill is null
            ? "NO_SELECTED_SKILL"
            : CompleteLoadoutText.Number(SelectedSkill.SkillId));

    internal string StableKey => string.Join('|',
        IdentityKey,
        ReasonCode,
        ReferenceItem?.StableKey ?? "NO_REFERENCE_ITEM",
        SelectedSkill?.StableKey ?? "NO_SELECTED_ITEM",
        ExpectedBudget?.StableKey ?? "NO_EXPECTED_BUDGET",
        SelectedBudget is null
            ? "NO_SELECTED_BUDGET"
            : BudgetKey(SelectedBudget),
        ExpectedUniversal?.StableKey ?? "NO_EXPECTED_UNIVERSAL",
        SelectedUniversal is null
            ? "NO_SELECTED_UNIVERSAL"
            : UniversalKey(SelectedUniversal),
        UnresolvedStatus.HasValue
            ? CompleteLoadoutText.EnumKey(UnresolvedStatus.Value)
            : "NO_UNRESOLVED_STATUS",
        string.Join("||", EvidenceReferences));

    private static CompleteLoadoutDeviation Item(
        CompleteLoadoutDeviationKind kind,
        string reasonCode,
        CompleteLoadoutReferenceItem referenceItem,
        CompleteLoadoutSelectedSkill selectedSkill,
        IEnumerable<string>? evidenceReferences) => new(
            kind,
            reasonCode,
            referenceItem.Category,
            referenceItem,
            selectedSkill,
            null,
            null,
            null,
            null,
            null,
            evidenceReferences);

    private static void ValidateSameIdentity(
        CompleteLoadoutReferenceItem referenceItem,
        CompleteLoadoutSelectedSkill selectedSkill)
    {
        ArgumentNullException.ThrowIfNull(referenceItem);
        ArgumentNullException.ThrowIfNull(selectedSkill);
        if (referenceItem.SkillId != selectedSkill.SkillId
            || referenceItem.Category != selectedSkill.Category)
        {
            throw new ArgumentException(
                "The reference and selected skills must have the same identity.");
        }
    }

    private static string BudgetKey(SlotBudget budget) => string.Join(':',
        CompleteLoadoutText.EnumKey(budget.Category),
        budget.Used.IsAvailable
            ? CompleteLoadoutText.Number(budget.Used.Value)
            : "UNAVAILABLE",
        CompleteLoadoutText.Number(budget.Capacity));

    private static string UniversalKey(GenericSlotAllocation allocation) =>
        string.Join(':',
            CompleteLoadoutText.Number(allocation.TotalSlots),
            CompleteLoadoutText.Number(allocation.Attack),
            CompleteLoadoutText.Number(allocation.Agility),
            CompleteLoadoutText.Number(allocation.Defense),
            CompleteLoadoutText.Number(allocation.Assistance),
            CompleteLoadoutText.Number(allocation.Unallocated));
}
