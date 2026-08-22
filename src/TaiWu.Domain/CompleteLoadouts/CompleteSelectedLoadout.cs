using System.Collections.Immutable;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Domain.CompleteLoadouts;

public sealed record CompleteLoadoutRoleAssignment
{
    public CompleteLoadoutRoleAssignment(
        TacticalRoleIdentity role,
        TacticalRoleUseKind useKind)
    {
        Role = role ?? throw new ArgumentNullException(nameof(role));
        UseKind = CompleteLoadoutText.Defined(useKind, nameof(useKind));
    }

    public TacticalRoleIdentity Role { get; }

    public TacticalRoleUseKind UseKind { get; }

    internal string StableKey => string.Join('|',
        CompleteLoadoutText.EnumKey(Role.Kind),
        Role.Code,
        CompleteLoadoutText.EnumKey(UseKind));
}

public sealed record CompleteLoadoutSelectedSkill
{
    public CompleteLoadoutSelectedSkill(
        int skillId,
        SkillCategory category,
        PracticeDirection direction,
        int effectiveCost,
        IEnumerable<CompleteLoadoutRoleAssignment>? roleAssignments = null)
    {
        if (skillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId));
        }

        if (effectiveCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(effectiveCost));
        }

        SkillId = skillId;
        Category = CompleteLoadoutText.Defined(category, nameof(category));
        Direction = CompleteLoadoutText.Defined(direction, nameof(direction));
        EffectiveCost = effectiveCost;
        RoleAssignments = CompleteLoadoutText.CopyUnique(
            roleAssignments ?? [],
            item => item.StableKey,
            "role assignment",
            nameof(roleAssignments));
    }

    public int SkillId { get; }

    public SkillCategory Category { get; }

    public PracticeDirection Direction { get; }

    public int EffectiveCost { get; }

    public ImmutableArray<CompleteLoadoutRoleAssignment> RoleAssignments
    { get; }

    internal string StableKey => string.Join('|',
        CompleteLoadoutText.Number(SkillId),
        CompleteLoadoutText.EnumKey(Category),
        CompleteLoadoutText.EnumKey(Direction),
        CompleteLoadoutText.Number(EffectiveCost),
        string.Join("||", RoleAssignments.Select(item => item.StableKey)));
}

public sealed record CompleteLoadoutCategorySelection
{
    public CompleteLoadoutCategorySelection(
        SkillCategory category,
        IEnumerable<CompleteLoadoutSelectedSkill> skills)
    {
        Category = CompleteLoadoutText.Defined(category, nameof(category));
        Skills = [.. CompleteLoadoutText.CopyUnique(
            skills,
            item => CompleteLoadoutText.Number(item.SkillId),
            "selected skill",
            nameof(skills)).OrderBy(item => item.SkillId)];
        if (Skills.Any(skill => skill.Category != Category))
        {
            throw new ArgumentException(
                "Every selected skill must match its category selection.",
                nameof(skills));
        }
    }

    public SkillCategory Category { get; }

    public ImmutableArray<CompleteLoadoutSelectedSkill> Skills { get; }

    internal string StableKey => string.Join('|',
        CompleteLoadoutText.EnumKey(Category),
        string.Join("||", Skills.Select(item => item.StableKey)));
}

public sealed record CompleteLoadoutActiveRoleChoice
{
    private CompleteLoadoutActiveRoleChoice(
        CompleteLoadoutActiveRoleKind kind,
        CompleteLoadoutActiveRoleChoiceState state,
        int? skillId)
    {
        Kind = CompleteLoadoutText.Defined(kind, nameof(kind));
        State = CompleteLoadoutText.Defined(state, nameof(state));
        if ((State == CompleteLoadoutActiveRoleChoiceState.Selected)
            != skillId.HasValue)
        {
            throw new ArgumentException(
                "Only a selected active role may carry a skill identity.",
                nameof(skillId));
        }

        if (skillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId));
        }

        SkillId = skillId;
    }

    public CompleteLoadoutActiveRoleKind Kind { get; }

    public CompleteLoadoutActiveRoleChoiceState State { get; }

    public int? SkillId { get; }

    public static CompleteLoadoutActiveRoleChoice None(
        CompleteLoadoutActiveRoleKind kind) => new(
            kind,
            CompleteLoadoutActiveRoleChoiceState.None,
            null);

    public static CompleteLoadoutActiveRoleChoice Selected(
        CompleteLoadoutActiveRoleKind kind,
        int skillId) => new(
            kind,
            CompleteLoadoutActiveRoleChoiceState.Selected,
            skillId);

    internal string StableKey => string.Join(':',
        CompleteLoadoutText.EnumKey(Kind),
        CompleteLoadoutText.EnumKey(State),
        SkillId.HasValue
            ? CompleteLoadoutText.Number(SkillId.Value)
            : "NO_SKILL");
}

public sealed record CompleteLoadoutTacticalRoleCoverage
{
    public CompleteLoadoutTacticalRoleCoverage(
        TacticalRoleIdentity role,
        CompleteLoadoutFeasibilityStatus status,
        IEnumerable<int>? contributingSkillIds = null,
        IEnumerable<string>? evidenceReferences = null)
    {
        Role = role ?? throw new ArgumentNullException(nameof(role));
        Status = CompleteLoadoutText.Defined(status, nameof(status));
        var contributors = (contributingSkillIds ?? []).ToImmutableArray();
        if (contributors.Any(skillId => skillId < 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(contributingSkillIds));
        }

        if (contributors.Distinct().Count() != contributors.Length)
        {
            throw new ArgumentException(
                "Tactical role contributors must be unique.",
                nameof(contributingSkillIds));
        }

        ContributingSkillIds = [.. contributors.Order()];
        if (Status == CompleteLoadoutFeasibilityStatus.Satisfied
            && ContributingSkillIds.IsEmpty)
        {
            throw new ArgumentException(
                "Satisfied tactical role coverage requires a contributor.",
                nameof(contributingSkillIds));
        }

        EvidenceReferences = CompleteLoadoutText.Evidence(
            evidenceReferences,
            nameof(evidenceReferences));
    }

    public TacticalRoleIdentity Role { get; }

    public CompleteLoadoutFeasibilityStatus Status { get; }

    public ImmutableArray<int> ContributingSkillIds { get; }

    public ImmutableArray<string> EvidenceReferences { get; }

    internal string IdentityKey => string.Join('|',
        CompleteLoadoutText.EnumKey(Role.Kind),
        Role.Code);

    internal string StableKey => string.Join('|',
        IdentityKey,
        CompleteLoadoutText.EnumKey(Status),
        string.Join(',', ContributingSkillIds.Select(
            CompleteLoadoutText.Number)),
        string.Join("||", EvidenceReferences));
}

public sealed record CompleteLoadoutUnusedCapacity
{
    public CompleteLoadoutUnusedCapacity(
        SkillCategory category,
        int value)
    {
        Category = CompleteLoadoutText.Defined(category, nameof(category));
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        Value = value;
    }

    public SkillCategory Category { get; }

    public int Value { get; }

    internal string StableKey => string.Join(':',
        CompleteLoadoutText.EnumKey(Category),
        CompleteLoadoutText.Number(Value));
}

public sealed record CompleteSelectedLoadout
{
    private readonly ImmutableDictionary<SkillCategory,
        CompleteLoadoutCategorySelection> _byCategory;

    public CompleteSelectedLoadout(
        IEnumerable<CompleteLoadoutCategorySelection> categories,
        SlotBudgetSet derivedBudgets,
        GenericSlotAllocation universalAllocation,
        CompleteLoadoutActiveRoleChoice activeDefense,
        CompleteLoadoutActiveRoleChoice activeAgility,
        IEnumerable<CompleteLoadoutTacticalRoleCoverage>? tacticalCoverage =
            null)
    {
        Categories = [.. CompleteLoadoutText.CopyUnique(
            categories,
            item => CompleteLoadoutText.EnumKey(item.Category),
            "category selection",
            nameof(categories)).OrderBy(item => item.Category)];
        var missing = Enum.GetValues<SkillCategory>()
            .Where(category => Categories.All(item => item.Category != category))
            .ToArray();
        if (missing.Length > 0)
        {
            throw new ArgumentException(
                "A selected complete loadout requires every category: "
                + string.Join(", ", missing),
                nameof(categories));
        }

        var selected = Categories.SelectMany(category => category.Skills)
            .ToArray();
        if (selected.GroupBy(skill => skill.SkillId)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "A skill may appear only once in a selected complete loadout.",
                nameof(categories));
        }

        Skills = [.. selected.OrderBy(skill => skill.Category)
            .ThenBy(skill => skill.SkillId)];
        DerivedBudgets = derivedBudgets
            ?? throw new ArgumentNullException(nameof(derivedBudgets));
        UniversalAllocation = universalAllocation
            ?? throw new ArgumentNullException(nameof(universalAllocation));
        ActiveDefense = activeDefense
            ?? throw new ArgumentNullException(nameof(activeDefense));
        ActiveAgility = activeAgility
            ?? throw new ArgumentNullException(nameof(activeAgility));
        if (ActiveDefense.Kind != CompleteLoadoutActiveRoleKind.Defense
            || ActiveAgility.Kind != CompleteLoadoutActiveRoleKind.Agility)
        {
            throw new ArgumentException(
                "Active role choices must be supplied in defense/agility order.");
        }

        TacticalCoverage = CompleteLoadoutText.CopyUnique(
            tacticalCoverage ?? [],
            item => item.IdentityKey,
            "tactical role coverage",
            nameof(tacticalCoverage));
        _byCategory = Categories.ToImmutableDictionary(
            category => category.Category);
        ValidateBudgets();
        ValidateActiveRole(ActiveDefense);
        ValidateActiveRole(ActiveAgility);
        if (ActiveDefense.SkillId.HasValue
            && ActiveDefense.SkillId == ActiveAgility.SkillId)
        {
            throw new ArgumentException(
                "One skill cannot be both active defense and active agility.");
        }

        if (TacticalCoverage.SelectMany(item => item.ContributingSkillIds)
            .Any(skillId => Skills.All(skill => skill.SkillId != skillId)))
        {
            throw new ArgumentException(
                "Tactical coverage can reference only selected skills.",
                nameof(tacticalCoverage));
        }

        foreach (var coverage in TacticalCoverage)
        {
            if (coverage.ContributingSkillIds.Any(skillId =>
                Skills.Single(skill => skill.SkillId == skillId)
                    .RoleAssignments.All(assignment =>
                        assignment.Role.Kind != coverage.Role.Kind
                        || !string.Equals(
                            assignment.Role.Code,
                            coverage.Role.Code,
                            StringComparison.Ordinal))))
            {
                throw new ArgumentException(
                    "Tactical coverage contributors require the matching selected role assignment.",
                    nameof(tacticalCoverage));
            }
        }

        UnusedCapacity = [.. DerivedBudgets.Values
            .Select(budget => new CompleteLoadoutUnusedCapacity(
                budget.Category,
                budget.Remaining.Value))];
        Fingerprint = CompleteLoadoutText.Fingerprint(SemanticKey);
    }

    public ImmutableArray<CompleteLoadoutCategorySelection> Categories
    { get; }

    public ImmutableArray<CompleteLoadoutSelectedSkill> Skills { get; }

    public SlotBudgetSet DerivedBudgets { get; }

    public GenericSlotAllocation UniversalAllocation { get; }

    public CompleteLoadoutActiveRoleChoice ActiveDefense { get; }

    public CompleteLoadoutActiveRoleChoice ActiveAgility { get; }

    public ImmutableArray<CompleteLoadoutUnusedCapacity> UnusedCapacity
    { get; }

    public ImmutableArray<CompleteLoadoutTacticalRoleCoverage> TacticalCoverage
    { get; }

    public string Fingerprint { get; }

    public bool Equals(CompleteSelectedLoadout? other) =>
        other is not null
        && string.Equals(
            Fingerprint,
            other.Fingerprint,
            StringComparison.Ordinal);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Fingerprint);

    public CompleteLoadoutCategorySelection this[SkillCategory category] =>
        _byCategory[CompleteLoadoutText.Defined(category, nameof(category))];

    internal string SemanticKey => string.Join('\n',
        "COMPLETE_SELECTED_LOADOUT_V1",
        UniversalKey(UniversalAllocation),
        ActiveDefense.StableKey,
        ActiveAgility.StableKey,
        string.Join("\n", Categories.Select(category => string.Join('|',
            category.StableKey,
            BudgetKey(DerivedBudgets[category.Category])))),
        string.Join("\n", TacticalCoverage.Select(item => item.StableKey)));

    private void ValidateBudgets()
    {
        foreach (var category in Categories)
        {
            var budget = DerivedBudgets[category.Category];
            if (!budget.Used.IsAvailable)
            {
                throw new ArgumentException(
                    "A selected complete loadout requires available derived usage.",
                    nameof(DerivedBudgets));
            }

            var used = category.Skills.Sum(skill => (long)skill.EffectiveCost);
            if (used != budget.Used.Value)
            {
                throw new ArgumentException(
                    "Derived budget use must equal selected effective costs.",
                    nameof(DerivedBudgets));
            }
        }
    }

    private void ValidateActiveRole(CompleteLoadoutActiveRoleChoice choice)
    {
        if (!choice.SkillId.HasValue)
        {
            return;
        }

        var skill = Skills.SingleOrDefault(
            item => item.SkillId == choice.SkillId.Value)
            ?? throw new ArgumentException(
                "An active role must reference a selected skill.");
        var expectedCategory = choice.Kind switch
        {
            CompleteLoadoutActiveRoleKind.Defense => SkillCategory.Defense,
            CompleteLoadoutActiveRoleKind.Agility => SkillCategory.Agility,
            _ => throw new ArgumentOutOfRangeException(nameof(choice))
        };
        var expectedUse = choice.Kind switch
        {
            CompleteLoadoutActiveRoleKind.Defense =>
                TacticalRoleUseKind.ActiveDefense,
            CompleteLoadoutActiveRoleKind.Agility =>
                TacticalRoleUseKind.ActiveAgility,
            _ => throw new ArgumentOutOfRangeException(nameof(choice))
        };
        if (skill.Category != expectedCategory
            || skill.RoleAssignments.All(role => role.UseKind != expectedUse))
        {
            throw new ArgumentException(
                "An active role requires a selected skill with the matching category and role assignment.");
        }
    }

    private static string BudgetKey(SlotBudget budget) => string.Join(':',
        CompleteLoadoutText.EnumKey(budget.Category),
        CompleteLoadoutText.Number(budget.Used.Value),
        CompleteLoadoutText.Number(budget.Capacity),
        CompleteLoadoutText.Number(budget.Remaining.Value));

    private static string UniversalKey(GenericSlotAllocation allocation) =>
        string.Join(':',
            CompleteLoadoutText.Number(allocation.TotalSlots),
            CompleteLoadoutText.Number(allocation.Attack),
            CompleteLoadoutText.Number(allocation.Agility),
            CompleteLoadoutText.Number(allocation.Defense),
            CompleteLoadoutText.Number(allocation.Assistance),
            CompleteLoadoutText.Number(allocation.Unallocated));
}
