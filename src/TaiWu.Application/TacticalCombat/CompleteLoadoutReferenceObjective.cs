using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Application.TacticalCombat;

public enum CompleteLoadoutReferenceObjectiveKind
{
    Registered,
    RequestSupplied
}

public static class CompleteLoadoutReferenceIds
{
    public const string AntiMagicSound =
        "ANTI_MAGIC_SOUND_COMPLETE_V1";
}

public sealed record CompleteLoadoutReferenceObjective
{
    private CompleteLoadoutReferenceObjective(
        CompleteLoadoutReferenceObjectiveKind kind,
        string? registeredReferenceId,
        CompleteLoadoutReference? suppliedReference)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        if ((kind == CompleteLoadoutReferenceObjectiveKind.Registered)
                != (registeredReferenceId is not null)
            || (kind == CompleteLoadoutReferenceObjectiveKind.RequestSupplied)
                != (suppliedReference is not null))
        {
            throw new ArgumentException(
                "A complete-loadout objective must select exactly one source.");
        }

        Kind = kind;
        RegisteredReferenceId = registeredReferenceId;
        SuppliedReference = suppliedReference;
    }

    public CompleteLoadoutReferenceObjectiveKind Kind { get; }

    public string? RegisteredReferenceId { get; }

    public CompleteLoadoutReference? SuppliedReference { get; }

    public static CompleteLoadoutReferenceObjective Registered(
        string referenceId)
    {
        if (string.IsNullOrWhiteSpace(referenceId))
        {
            throw new ArgumentException(
                "A registered reference identity is required.",
                nameof(referenceId));
        }

        return new(
            CompleteLoadoutReferenceObjectiveKind.Registered,
            referenceId.Trim(),
            null);
    }

    public static CompleteLoadoutReferenceObjective Supplied(
        CompleteLoadoutReference reference) => new(
            CompleteLoadoutReferenceObjectiveKind.RequestSupplied,
            null,
            reference ?? throw new ArgumentNullException(nameof(reference)));
}

internal static class CompleteLoadoutReferenceCatalogue
{
    internal const string AntiMagicSoundReferenceId =
        CompleteLoadoutReferenceIds.AntiMagicSound;

    internal static CompleteLoadoutReference Resolve(
        string gameDataVersion,
        CompleteLoadoutReferenceObjective objective,
        TacticalCombatRuleResolution resolution)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameDataVersion);
        ArgumentNullException.ThrowIfNull(objective);
        ArgumentNullException.ThrowIfNull(resolution);
        if (!string.Equals(
                gameDataVersion,
                resolution.GameDataVersion,
                StringComparison.Ordinal)
            || !resolution.IsResolved)
        {
            throw new InvalidOperationException(
                "A complete-loadout reference requires one resolved snapshot-version rule set.");
        }

        return objective.Kind switch
        {
            CompleteLoadoutReferenceObjectiveKind.Registered =>
                Registered(gameDataVersion, objective.RegisteredReferenceId!),
            CompleteLoadoutReferenceObjectiveKind.RequestSupplied =>
                ValidateSupplied(
                    gameDataVersion,
                    objective.SuppliedReference!,
                    resolution),
            _ => throw new ArgumentOutOfRangeException(nameof(objective))
        };
    }

    private static CompleteLoadoutReference Registered(
        string gameDataVersion,
        string referenceId)
    {
        if (!string.Equals(
                referenceId,
                AntiMagicSoundReferenceId,
                StringComparison.Ordinal))
        {
            throw new KeyNotFoundException(
                "The requested complete-loadout reference is not registered.");
        }

        var rules = VerifiedTacticalCombatRuleSets.FindExact(gameDataVersion)
            ?? throw new NotSupportedException(
                "The snapshot GameData version has no complete-loadout registry.");
        return BuildAntiMagicSoundReference(rules);
    }

    private static CompleteLoadoutReference ValidateSupplied(
        string gameDataVersion,
        CompleteLoadoutReference reference,
        TacticalCombatRuleResolution resolution)
    {
        if (reference.Source.Kind
                != CompleteLoadoutReferenceSourceKind.ApiRequestObjective
            || !string.Equals(
                reference.Source.SourceVersion,
                gameDataVersion,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "A request-supplied reference must be labelled as an API objective for the exact snapshot version.",
                nameof(reference));
        }

        var roles = resolution.Roles.Select(item => item.Rule).ToArray();
        foreach (var item in reference.Items)
        {
            foreach (var intent in item.RoleIntents.Where(value =>
                value.Kind == CompleteLoadoutRoleIntentKind.Tactical))
            {
                var role = roles.SingleOrDefault(value =>
                    value.Identity == intent.TacticalRole);
                if (role is null
                    || role.SkillId != item.SkillId
                    || item.Direction.State
                        == CompleteLoadoutDirectionRequirementState.Exact
                    && role.Direction != item.Direction.Direction)
                {
                    throw new ArgumentException(
                        "A request-supplied tactical intent must match a registered skill, direction, and role.",
                        nameof(reference));
                }
            }
        }

        return reference;
    }

    private static CompleteLoadoutReference BuildAntiMagicSoundReference(
        TacticalCombatRuleSet rules)
    {
        var version = rules.SupportedGameDataVersions.Single();
        var specs = new[]
        {
            new Spec(0, SkillCategory.Neigong, null, 1,
                ContributesUniversal: true),
            new Spec(105, SkillCategory.Neigong, PracticeDirection.Reverse, 1,
                [SkillCategory.Attack, SkillCategory.Agility]),
            new Spec(5, SkillCategory.Neigong, null, 1,
                [SkillCategory.Attack, SkillCategory.Defense]),
            new Spec(41, SkillCategory.Neigong, null, 1,
                [SkillCategory.Defense],
                ContributesUniversal: true),
            new Spec(42, SkillCategory.Neigong, null, 1,
                [SkillCategory.Attack, SkillCategory.Defense]),
            new Spec(40, SkillCategory.Neigong, PracticeDirection.Reverse, 1,
                [SkillCategory.Attack, SkillCategory.Defense]),
            new Spec(604, SkillCategory.Attack, PracticeDirection.Reverse, 3),
            new Spec(686, SkillCategory.Attack, PracticeDirection.Reverse, 2),
            new Spec(602, SkillCategory.Attack, PracticeDirection.Reverse, 2),
            new Spec(616, SkillCategory.Attack, PracticeDirection.Reverse, 1),
            new Spec(599, SkillCategory.Attack, PracticeDirection.Reverse, 1),
            new Spec(134, SkillCategory.Agility, PracticeDirection.Reverse, 3),
            new Spec(150, SkillCategory.Agility, PracticeDirection.Reverse, 1),
            new Spec(151, SkillCategory.Agility, PracticeDirection.Reverse, 1),
            new Spec(147, SkillCategory.Agility, PracticeDirection.Reverse, 1),
            new Spec(148, SkillCategory.Agility, PracticeDirection.Reverse, 1),
            new Spec(295, SkillCategory.Defense, PracticeDirection.Reverse, 3),
            new Spec(303, SkillCategory.Defense, PracticeDirection.Reverse, 3),
            new Spec(2, SkillCategory.Defense, null, 1),
            new Spec(289, SkillCategory.Defense, PracticeDirection.Reverse, 1),
            new Spec(267, SkillCategory.Assistance, PracticeDirection.Direct, 1),
            new Spec(265, SkillCategory.Assistance, PracticeDirection.Reverse, 1),
            new Spec(280, SkillCategory.Assistance, PracticeDirection.Reverse, 1),
            new Spec(252, SkillCategory.Assistance, PracticeDirection.Direct, 1)
        };
        var items = specs.Select(spec => Item(spec, rules)).ToArray();
        var budgets = new Dictionary<SkillCategory, (int Used, int Capacity)>
        {
            [SkillCategory.Neigong] = (6, 6),
            [SkillCategory.Attack] = (9, 10),
            [SkillCategory.Agility] = (7, 7),
            [SkillCategory.Defense] = (8, 9),
            [SkillCategory.Assistance] = (4, 4)
        };
        var categories = Enum.GetValues<SkillCategory>().Select(category =>
            new CompleteLoadoutCategoryObjective(
                category,
                CompleteLoadoutCategoryRequirement.Required,
                items.Where(item => item.Category == category),
                CompleteLoadoutBudgetTarget.Known(
                    budgets[category].Used,
                    budgets[category].Capacity)));
        return new CompleteLoadoutReference(
            new CompleteLoadoutReferenceSource(
                CompleteLoadoutReferenceSourceKind.VerifiedTargetObjective,
                AntiMagicSoundReferenceId,
                version),
            CompleteLoadoutPreparationHorizon.VerifiedManualPreparation,
            categories,
            CompleteLoadoutUniversalTarget.Known(
                new GenericSlotAllocation(8, 2, 4, 0, 2)));
    }

    private static CompleteLoadoutReferenceItem Item(
        Spec spec,
        TacticalCombatRuleSet rules)
    {
        var role = rules.Roles.SingleOrDefault(candidate =>
            candidate.SkillId == spec.SkillId
            && (!spec.Direction.HasValue
                || candidate.Direction == spec.Direction.Value));
        List<CompleteLoadoutRoleIntent> intents = [];
        if (role is not null)
        {
            intents.Add(CompleteLoadoutRoleIntent.Tactical(
                role.Identity.Code,
                role.Identity));
        }
        else
        {
            intents.AddRange((spec.ContributionCategories ?? [])
                .Select(category =>
                    CompleteLoadoutRoleIntent.CategoryCapacity(
                        "VERIFIED_CATEGORY_CONTRIBUTION",
                        category)));
            if (spec.ContributesUniversal)
            {
                intents.Add(CompleteLoadoutRoleIntent.UniversalCapacity(
                    "VERIFIED_UNIVERSAL_CONTRIBUTION"));
            }

            if (intents.Count == 0)
            {
                intents.Add(CompleteLoadoutRoleIntent.ReferenceParityOnly(
                    "REFERENCE_PARITY"));
            }
        }

        return new CompleteLoadoutReferenceItem(
            spec.SkillId,
            spec.Category,
            spec.Direction.HasValue
                ? CompleteLoadoutDirectionRequirement.Exact(
                    spec.Direction.Value)
                : CompleteLoadoutDirectionRequirement.AnyVerified(),
            CompleteLoadoutEffectiveCostExpectation.Known(spec.Cost),
            intents);
    }

    private sealed record Spec(
        int SkillId,
        SkillCategory Category,
        PracticeDirection? Direction,
        int Cost,
        IReadOnlyCollection<SkillCategory>? ContributionCategories = null,
        bool ContributesUniversal = false);
}
