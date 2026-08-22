using System.Collections.Immutable;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Domain.CompleteLoadouts;

public sealed record CompleteLoadoutReferenceLimits
{
    public const int DefaultMaximumItems = 32;

    public CompleteLoadoutReferenceLimits(
        int maximumItems = DefaultMaximumItems)
    {
        if (maximumItems is <= 0 or > 256)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumItems));
        }

        MaximumItems = maximumItems;
    }

    public int MaximumItems { get; }

    internal string StableKey => CompleteLoadoutText.Number(MaximumItems);
}

public sealed record CompleteLoadoutReferenceSource
{
    public CompleteLoadoutReferenceSource(
        CompleteLoadoutReferenceSourceKind kind,
        string referenceId,
        string sourceVersion)
    {
        Kind = CompleteLoadoutText.Defined(kind, nameof(kind));
        ReferenceId = CompleteLoadoutText.Code(
            referenceId,
            nameof(referenceId));
        SourceVersion = CompleteLoadoutText.Stable(
            sourceVersion,
            nameof(sourceVersion));
    }

    public CompleteLoadoutReferenceSourceKind Kind { get; }

    public string ReferenceId { get; }

    public string SourceVersion { get; }

    internal string StableKey => string.Join('|',
        CompleteLoadoutText.EnumKey(Kind),
        ReferenceId,
        SourceVersion);
}

public sealed record CompleteLoadoutDirectionRequirement
{
    private CompleteLoadoutDirectionRequirement(
        CompleteLoadoutDirectionRequirementState state,
        PracticeDirection? direction)
    {
        State = CompleteLoadoutText.Defined(state, nameof(state));
        if (direction.HasValue)
        {
            _ = CompleteLoadoutText.Defined(
                direction.Value,
                nameof(direction));
        }

        if ((State == CompleteLoadoutDirectionRequirementState.Exact)
            != direction.HasValue)
        {
            throw new ArgumentException(
                "Only an exact direction requirement may carry a normalized direction.",
                nameof(direction));
        }

        Direction = direction;
    }

    public CompleteLoadoutDirectionRequirementState State { get; }

    public PracticeDirection? Direction { get; }

    public static CompleteLoadoutDirectionRequirement Exact(
        PracticeDirection direction) => new(
            CompleteLoadoutDirectionRequirementState.Exact,
            direction);

    public static CompleteLoadoutDirectionRequirement AnyVerified() => new(
        CompleteLoadoutDirectionRequirementState.AnyVerified,
        null);

    public static CompleteLoadoutDirectionRequirement Unknown() => new(
        CompleteLoadoutDirectionRequirementState.Unknown,
        null);

    public bool Matches(PracticeDirection direction)
    {
        _ = CompleteLoadoutText.Defined(direction, nameof(direction));
        return State switch
        {
            CompleteLoadoutDirectionRequirementState.Exact =>
                Direction == direction,
            CompleteLoadoutDirectionRequirementState.AnyVerified => true,
            CompleteLoadoutDirectionRequirementState.Unknown => false,
            _ => false
        };
    }

    internal string StableKey => string.Join(':',
        CompleteLoadoutText.EnumKey(State),
        Direction.HasValue
            ? CompleteLoadoutText.EnumKey(Direction.Value)
            : "NO_DIRECTION");
}

public sealed record CompleteLoadoutEffectiveCostExpectation
{
    private CompleteLoadoutEffectiveCostExpectation(
        CompleteLoadoutEffectiveCostState state,
        int? value)
    {
        State = CompleteLoadoutText.Defined(state, nameof(state));
        if ((State == CompleteLoadoutEffectiveCostState.Known)
            != value.HasValue)
        {
            throw new ArgumentException(
                "Only a known effective-cost expectation may carry a value.",
                nameof(value));
        }

        if (value is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        Value = value;
    }

    public CompleteLoadoutEffectiveCostState State { get; }

    public int? Value { get; }

    public static CompleteLoadoutEffectiveCostExpectation Known(int value) =>
        new(CompleteLoadoutEffectiveCostState.Known, value);

    public static CompleteLoadoutEffectiveCostExpectation Unknown() =>
        new(CompleteLoadoutEffectiveCostState.Unknown, null);

    internal string StableKey => string.Join(':',
        CompleteLoadoutText.EnumKey(State),
        Value.HasValue
            ? CompleteLoadoutText.Number(Value.Value)
            : "NO_COST");
}

public sealed record CompleteLoadoutBudgetTarget
{
    private CompleteLoadoutBudgetTarget(
        CompleteLoadoutBudgetTargetState state,
        int? used,
        int? capacity)
    {
        State = CompleteLoadoutText.Defined(state, nameof(state));
        if ((State == CompleteLoadoutBudgetTargetState.Known)
            != (used.HasValue && capacity.HasValue))
        {
            throw new ArgumentException(
                "Only a known budget target may carry used and capacity values.");
        }

        if (used < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(used));
        }

        if (capacity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        if (used > capacity)
        {
            throw new ArgumentException(
                "A reference budget cannot use more than its capacity.",
                nameof(used));
        }

        Used = used;
        Capacity = capacity;
    }

    public CompleteLoadoutBudgetTargetState State { get; }

    public int? Used { get; }

    public int? Capacity { get; }

    public static CompleteLoadoutBudgetTarget Known(
        int used,
        int capacity) => new(
            CompleteLoadoutBudgetTargetState.Known,
            used,
            capacity);

    public static CompleteLoadoutBudgetTarget Unavailable() => new(
        CompleteLoadoutBudgetTargetState.Unavailable,
        null,
        null);

    internal string StableKey => string.Join(':',
        CompleteLoadoutText.EnumKey(State),
        Used.HasValue ? CompleteLoadoutText.Number(Used.Value) : "NO_USED",
        Capacity.HasValue
            ? CompleteLoadoutText.Number(Capacity.Value)
            : "NO_CAPACITY");
}

public sealed record CompleteLoadoutUniversalTarget
{
    private CompleteLoadoutUniversalTarget(
        CompleteLoadoutUniversalTargetState state,
        GenericSlotAllocation? allocation)
    {
        State = CompleteLoadoutText.Defined(state, nameof(state));
        if ((State == CompleteLoadoutUniversalTargetState.Known)
            != (allocation is not null))
        {
            throw new ArgumentException(
                "Only a known universal target may carry an allocation.",
                nameof(allocation));
        }

        Allocation = allocation;
    }

    public CompleteLoadoutUniversalTargetState State { get; }

    public GenericSlotAllocation? Allocation { get; }

    public static CompleteLoadoutUniversalTarget Known(
        GenericSlotAllocation allocation) => new(
            CompleteLoadoutUniversalTargetState.Known,
            allocation ?? throw new ArgumentNullException(nameof(allocation)));

    public static CompleteLoadoutUniversalTarget Unavailable() => new(
        CompleteLoadoutUniversalTargetState.Unavailable,
        null);

    internal string StableKey => Allocation is null
        ? CompleteLoadoutText.EnumKey(State) + ":NO_ALLOCATION"
        : string.Join(':',
            CompleteLoadoutText.EnumKey(State),
            CompleteLoadoutText.Number(Allocation.TotalSlots),
            CompleteLoadoutText.Number(Allocation.Attack),
            CompleteLoadoutText.Number(Allocation.Agility),
            CompleteLoadoutText.Number(Allocation.Defense),
            CompleteLoadoutText.Number(Allocation.Assistance),
            CompleteLoadoutText.Number(Allocation.Unallocated));
}

public sealed record CompleteLoadoutRoleIntent
{
    private CompleteLoadoutRoleIntent(
        CompleteLoadoutRoleIntentKind kind,
        string code,
        SkillCategory? contributionCategory,
        TacticalRoleIdentity? tacticalRole)
    {
        Kind = CompleteLoadoutText.Defined(kind, nameof(kind));
        Code = CompleteLoadoutText.Code(code, nameof(code));
        if (contributionCategory.HasValue)
        {
            _ = CompleteLoadoutText.Defined(
                contributionCategory.Value,
                nameof(contributionCategory));
        }

        if (Kind == CompleteLoadoutRoleIntentKind.CategoryCapacity)
        {
            if (!contributionCategory.HasValue
                || contributionCategory == SkillCategory.Neigong)
            {
                throw new ArgumentException(
                    "A category-capacity intent requires a downstream category.",
                    nameof(contributionCategory));
            }
        }
        else if (contributionCategory.HasValue)
        {
            throw new ArgumentException(
                "Only a category-capacity intent may name a contribution category.",
                nameof(contributionCategory));
        }

        if ((Kind == CompleteLoadoutRoleIntentKind.Tactical)
            != (tacticalRole is not null))
        {
            throw new ArgumentException(
                "Only a tactical intent may carry a tactical role identity.",
                nameof(tacticalRole));
        }

        ContributionCategory = contributionCategory;
        TacticalRole = tacticalRole;
    }

    public CompleteLoadoutRoleIntentKind Kind { get; }

    public string Code { get; }

    public SkillCategory? ContributionCategory { get; }

    public TacticalRoleIdentity? TacticalRole { get; }

    public static CompleteLoadoutRoleIntent Tactical(
        string code,
        TacticalRoleIdentity role) => new(
            CompleteLoadoutRoleIntentKind.Tactical,
            code,
            null,
            role ?? throw new ArgumentNullException(nameof(role)));

    public static CompleteLoadoutRoleIntent CategoryCapacity(
        string code,
        SkillCategory category) => new(
            CompleteLoadoutRoleIntentKind.CategoryCapacity,
            code,
            category,
            null);

    public static CompleteLoadoutRoleIntent UniversalCapacity(string code) =>
        new(
            CompleteLoadoutRoleIntentKind.UniversalCapacity,
            code,
            null,
            null);

    public static CompleteLoadoutRoleIntent ReferenceParityOnly(string code) =>
        new(
            CompleteLoadoutRoleIntentKind.ReferenceParityOnly,
            code,
            null,
            null);

    internal string StableKey => string.Join('|',
        CompleteLoadoutText.EnumKey(Kind),
        Code,
        ContributionCategory.HasValue
            ? CompleteLoadoutText.EnumKey(ContributionCategory.Value)
            : "NO_CATEGORY",
        TacticalRole is null
            ? "NO_TACTICAL_ROLE"
            : string.Join('-',
                CompleteLoadoutText.EnumKey(TacticalRole.Kind),
                TacticalRole.Code));
}

public sealed record CompleteLoadoutReferenceItem
{
    public CompleteLoadoutReferenceItem(
        int skillId,
        SkillCategory category,
        CompleteLoadoutDirectionRequirement direction,
        CompleteLoadoutEffectiveCostExpectation effectiveCost,
        IEnumerable<CompleteLoadoutRoleIntent> roleIntents)
    {
        if (skillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId));
        }

        SkillId = skillId;
        Category = CompleteLoadoutText.Defined(category, nameof(category));
        Direction = direction
            ?? throw new ArgumentNullException(nameof(direction));
        EffectiveCost = effectiveCost
            ?? throw new ArgumentNullException(nameof(effectiveCost));
        RoleIntents = CompleteLoadoutText.CopyUnique(
            roleIntents,
            item => item.StableKey,
            "role intent",
            nameof(roleIntents));
        if (RoleIntents.IsEmpty)
        {
            throw new ArgumentException(
                "A reference item requires at least one typed role intent.",
                nameof(roleIntents));
        }
    }

    public int SkillId { get; }

    public SkillCategory Category { get; }

    public CompleteLoadoutDirectionRequirement Direction { get; }

    public CompleteLoadoutEffectiveCostExpectation EffectiveCost { get; }

    public ImmutableArray<CompleteLoadoutRoleIntent> RoleIntents { get; }

    internal string StableKey => string.Join('|',
        CompleteLoadoutText.Number(SkillId),
        CompleteLoadoutText.EnumKey(Category),
        Direction.StableKey,
        EffectiveCost.StableKey,
        string.Join("||", RoleIntents.Select(item => item.StableKey)));
}

public sealed record CompleteLoadoutCategoryObjective
{
    public CompleteLoadoutCategoryObjective(
        SkillCategory category,
        CompleteLoadoutCategoryRequirement requirement,
        IEnumerable<CompleteLoadoutReferenceItem> items,
        CompleteLoadoutBudgetTarget displayedBudget)
    {
        Category = CompleteLoadoutText.Defined(category, nameof(category));
        Requirement = CompleteLoadoutText.Defined(
            requirement,
            nameof(requirement));
        Items = [.. CompleteLoadoutText.CopyUnique(
            items,
            item => CompleteLoadoutText.Number(item.SkillId),
            "reference skill",
            nameof(items)).OrderBy(item => item.SkillId)];
        DisplayedBudget = displayedBudget
            ?? throw new ArgumentNullException(nameof(displayedBudget));

        if (Items.Any(item => item.Category != Category))
        {
            throw new ArgumentException(
                "Every reference item must match its category objective.",
                nameof(items));
        }

        if (Requirement == CompleteLoadoutCategoryRequirement.Required
            && Items.IsEmpty)
        {
            throw new ArgumentException(
                "A required category objective cannot be empty.",
                nameof(items));
        }

        if (DisplayedBudget.State == CompleteLoadoutBudgetTargetState.Known
            && Items.All(item => item.EffectiveCost.State
                == CompleteLoadoutEffectiveCostState.Known)
            && Items.Sum(item => (long)item.EffectiveCost.Value!.Value)
                != DisplayedBudget.Used)
        {
            throw new ArgumentException(
                "A known reference budget use must equal the known item costs.",
                nameof(displayedBudget));
        }
    }

    public SkillCategory Category { get; }

    public CompleteLoadoutCategoryRequirement Requirement { get; }

    public ImmutableArray<CompleteLoadoutReferenceItem> Items { get; }

    public CompleteLoadoutBudgetTarget DisplayedBudget { get; }

    internal string StableKey => string.Join('|',
        CompleteLoadoutText.EnumKey(Category),
        CompleteLoadoutText.EnumKey(Requirement),
        DisplayedBudget.StableKey,
        string.Join("||", Items.Select(item => item.StableKey)));
}

public sealed record CompleteLoadoutReference
{
    private readonly ImmutableDictionary<SkillCategory,
        CompleteLoadoutCategoryObjective> _byCategory;

    public CompleteLoadoutReference(
        CompleteLoadoutReferenceSource source,
        CompleteLoadoutPreparationHorizon preparationHorizon,
        IEnumerable<CompleteLoadoutCategoryObjective> categories,
        CompleteLoadoutUniversalTarget universalTarget,
        CompleteLoadoutReferenceLimits? limits = null)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        PreparationHorizon = CompleteLoadoutText.Defined(
            preparationHorizon,
            nameof(preparationHorizon));
        UniversalTarget = universalTarget
            ?? throw new ArgumentNullException(nameof(universalTarget));
        Limits = limits ?? new CompleteLoadoutReferenceLimits();
        Categories = [.. CompleteLoadoutText.CopyUnique(
            categories,
            item => CompleteLoadoutText.EnumKey(item.Category),
            "category objective",
            nameof(categories)).OrderBy(item => item.Category)];

        var missing = Enum.GetValues<SkillCategory>()
            .Where(category => Categories.All(item => item.Category != category))
            .ToArray();
        if (missing.Length > 0)
        {
            throw new ArgumentException(
                "A complete reference requires one objective for every category: "
                + string.Join(", ", missing),
                nameof(categories));
        }

        var allItems = Categories.SelectMany(category => category.Items)
            .ToArray();
        if (allItems.Length == 0)
        {
            throw new ArgumentException(
                "A complete reference requires at least one skill objective.",
                nameof(categories));
        }

        if (allItems.Length > Limits.MaximumItems)
        {
            throw new ArgumentException(
                "The complete reference exceeds its configured item limit.",
                nameof(categories));
        }

        if (allItems.GroupBy(item => item.SkillId)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "A skill identity may appear only once in a complete reference.",
                nameof(categories));
        }

        Items = [.. allItems.OrderBy(item => item.Category)
            .ThenBy(item => item.SkillId)];
        _byCategory = Categories.ToImmutableDictionary(
            category => category.Category);
        Fingerprint = CompleteLoadoutText.Fingerprint(SemanticKey);
    }

    public CompleteLoadoutReferenceSource Source { get; }

    public CompleteLoadoutPreparationHorizon PreparationHorizon { get; }

    public ImmutableArray<CompleteLoadoutCategoryObjective> Categories { get; }

    public ImmutableArray<CompleteLoadoutReferenceItem> Items { get; }

    public CompleteLoadoutUniversalTarget UniversalTarget { get; }

    public CompleteLoadoutReferenceLimits Limits { get; }

    public string Fingerprint { get; }

    public bool Equals(CompleteLoadoutReference? other) =>
        other is not null
        && string.Equals(
            Fingerprint,
            other.Fingerprint,
            StringComparison.Ordinal);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Fingerprint);

    public CompleteLoadoutCategoryObjective this[SkillCategory category] =>
        _byCategory[CompleteLoadoutText.Defined(category, nameof(category))];

    internal string SemanticKey => string.Join('\n',
        "COMPLETE_LOADOUT_REFERENCE_V1",
        Source.StableKey,
        CompleteLoadoutText.EnumKey(PreparationHorizon),
        Limits.StableKey,
        UniversalTarget.StableKey,
        string.Join("\n", Categories.Select(item => item.StableKey)));
}
