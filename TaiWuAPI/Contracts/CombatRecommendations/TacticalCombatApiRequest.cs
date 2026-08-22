using System.ComponentModel.DataAnnotations;
using TaiWu.Application.CombatSnapshots;
using TaiWu.Application.Localization;
using TaiWu.Application.TacticalCombat;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.CombatRecommendations;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;

namespace TaiWuAPI.Contracts.CombatRecommendations;

public sealed record TacticalPlanningApiRequest
{
    [Required]
    public IReadOnlyList<TacticalRuleObservationApiRequest> Observations
    {
        get;
        init;
    } = [];

    [Required]
    public TacticalSearchBoundsApiRequest Bounds { get; init; } = new();

    [StringLength(160, MinimumLength = 1)]
    public string? CompleteReferenceId { get; init; }

    public CompleteLoadoutReferenceApiRequest? CompleteReference { get; init; }

    public CompleteLoadoutSearchBoundsApiRequest? CompleteBounds { get; init; }

    internal TacticalCombatRecommendationRequest ToApplication(
        string saveFilePath,
        int targetCharacterId,
        RecommendationPolicy policy,
        PlayerLoadoutObservation? observation,
        TaiwuLanguage language)
    {
        if (Observations is null || Bounds is null)
        {
            throw new ArgumentException(
                "Tactical observations and bounds are required.");
        }

        if (CompleteReferenceId is not null && CompleteReference is not null)
        {
            throw new ArgumentException(
                "Select either a registered complete reference or one typed request reference.");
        }

        if (Observations.Any(item => item is null)
            || Observations.Any(item => !item.HasDefinedEnums()))
        {
            throw new ArgumentException(
                "Every tactical observation must contain valid typed tokens.");
        }

        var snapshotRequest = new CombatSnapshotReadRequest(
            saveFilePath,
            targetCharacterId,
            observation,
            language);
        var contextRequest = new TacticalExecutionContextReadRequest(
            snapshotRequest,
            targetGoalCodes: [],
            Observations.Select(item => item.ToDomain()),
            proposal: null,
            useSnapshotVersionRegistry: true);
        return new TacticalCombatRecommendationRequest(
            playerCharacterId: null,
            policy,
            new TacticalLoadoutSearchReadRequest(
                contextRequest,
                Bounds.ToDomain()),
            completeLoadoutObjective: CompleteReferenceId is not null
                ? CompleteLoadoutReferenceObjective.Registered(
                    CompleteReferenceId)
                : CompleteReference is not null
                    ? CompleteLoadoutReferenceObjective.Supplied(
                        CompleteReference.ToDomain())
                    : null,
            completeLoadoutBounds: CompleteReferenceId is null
                    && CompleteReference is null
                ? null
                : (CompleteBounds
                    ?? new CompleteLoadoutSearchBoundsApiRequest()).ToDomain());
    }
}

public sealed record TacticalRuleObservationApiRequest
{
    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string Identity { get; init; } = string.Empty;

    public TacticalRuleEvidenceScope Scope { get; init; }

    public TacticalEvidenceSourceKind Source { get; init; }

    public TacticalRuleEvidenceDisposition Disposition { get; init; }

    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string EvidenceIdentity { get; init; } = string.Empty;

    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string ScopeIdentity { get; init; } = string.Empty;

    internal TacticalRuleEvidenceObservation ToDomain()
    {
        if (!Enum.IsDefined(Scope)
            || !Enum.IsDefined(Source)
            || !Enum.IsDefined(Disposition))
        {
            throw new ArgumentException(
                "Tactical observation enum tokens are invalid.");
        }

        return new TacticalRuleEvidenceObservation(
            new TacticalRuleEvidenceIdentity(Identity),
            Scope,
            Source,
            Disposition,
            new TacticalEvidenceReference(
                Source,
                EvidenceIdentity,
                "SNAPSHOT_VERSION_PENDING",
                "TACTICAL_RULE_VERSION_PENDING",
                ScopeIdentity));
    }

    internal bool HasDefinedEnums() =>
        Enum.IsDefined(Scope)
        && Enum.IsDefined(Source)
        && Enum.IsDefined(Disposition);
}

public sealed record CompleteLoadoutSearchBoundsApiRequest
{
    public int MaximumReferenceItems { get; init; } = 32;

    public int MaximumDeterministicVariants { get; init; } = 128;

    public int MaximumOptions { get; init; } = 32;

    public int MaximumExploredCombinations { get; init; } = 65_536;

    public int MaximumElapsedMilliseconds { get; init; } = 2_000;

    public int MaximumResults { get; init; } = 256;

    internal CompleteLoadoutSearchBounds ToDomain() => new(
        MaximumReferenceItems,
        MaximumDeterministicVariants,
        MaximumOptions,
        MaximumExploredCombinations,
        TimeSpan.FromMilliseconds(MaximumElapsedMilliseconds),
        MaximumResults);
}

public sealed record CompleteLoadoutReferenceApiRequest
{
    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string ReferenceId { get; init; } = string.Empty;

    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string SourceVersion { get; init; } = string.Empty;

    public CompleteLoadoutPreparationHorizon PreparationHorizon { get; init; }

    [Required]
    public IReadOnlyList<CompleteLoadoutCategoryApiRequest> Categories
    { get; init; } = [];

    [Required]
    public CompleteLoadoutUniversalApiRequest Universal { get; init; } = new();

    public int MaximumItems { get; init; } = 32;

    internal CompleteLoadoutReference ToDomain()
    {
        if (!Enum.IsDefined(PreparationHorizon)
            || Categories is null
            || Categories.Any(item => item is null)
            || Universal is null)
        {
            throw new ArgumentException(
                "The complete-loadout reference contains invalid typed values.");
        }

        return new CompleteLoadoutReference(
            new CompleteLoadoutReferenceSource(
                CompleteLoadoutReferenceSourceKind.ApiRequestObjective,
                ReferenceId,
                SourceVersion),
            PreparationHorizon,
            Categories.Select(item => item.ToDomain()),
            Universal.ToDomain(),
            new CompleteLoadoutReferenceLimits(MaximumItems));
    }
}

public sealed record CompleteLoadoutCategoryApiRequest
{
    public SkillCategory Category { get; init; }

    public CompleteLoadoutCategoryRequirement Requirement { get; init; }

    [Required]
    public IReadOnlyList<CompleteLoadoutReferenceItemApiRequest> Items
    { get; init; } = [];

    [Required]
    public CompleteLoadoutBudgetApiRequest DisplayedBudget { get; init; } =
        new();

    internal CompleteLoadoutCategoryObjective ToDomain()
    {
        if (!Enum.IsDefined(Category)
            || !Enum.IsDefined(Requirement)
            || Items is null
            || Items.Any(item => item is null)
            || DisplayedBudget is null)
        {
            throw new ArgumentException(
                "A complete-loadout category contains invalid typed values.");
        }

        return new CompleteLoadoutCategoryObjective(
            Category,
            Requirement,
            Items.Select(item => item.ToDomain(Category)),
            DisplayedBudget.ToDomain());
    }
}

public sealed record CompleteLoadoutReferenceItemApiRequest
{
    public int SkillId { get; init; }

    public CompleteLoadoutDirectionRequirementState DirectionState
    { get; init; }

    public PracticeDirection? Direction { get; init; }

    public CompleteLoadoutEffectiveCostState EffectiveCostState { get; init; }

    public int? EffectiveCost { get; init; }

    [Required]
    public IReadOnlyList<CompleteLoadoutRoleIntentApiRequest> RoleIntents
    { get; init; } = [];

    internal CompleteLoadoutReferenceItem ToDomain(SkillCategory category)
    {
        if (!Enum.IsDefined(DirectionState)
            || !Enum.IsDefined(EffectiveCostState)
            || RoleIntents is null
            || RoleIntents.Any(item => item is null))
        {
            throw new ArgumentException(
                "A complete-loadout item contains invalid typed values.");
        }

        var direction = DirectionState switch
        {
            CompleteLoadoutDirectionRequirementState.Exact when
                Direction.HasValue =>
                CompleteLoadoutDirectionRequirement.Exact(Direction.Value),
            CompleteLoadoutDirectionRequirementState.AnyVerified when
                !Direction.HasValue =>
                CompleteLoadoutDirectionRequirement.AnyVerified(),
            CompleteLoadoutDirectionRequirementState.Unknown when
                !Direction.HasValue =>
                CompleteLoadoutDirectionRequirement.Unknown(),
            _ => throw new ArgumentException(
                "Direction state and normalized direction are inconsistent.")
        };
        var cost = EffectiveCostState switch
        {
            CompleteLoadoutEffectiveCostState.Known when
                EffectiveCost.HasValue =>
                CompleteLoadoutEffectiveCostExpectation.Known(
                    EffectiveCost.Value),
            CompleteLoadoutEffectiveCostState.Unknown when
                !EffectiveCost.HasValue =>
                CompleteLoadoutEffectiveCostExpectation.Unknown(),
            _ => throw new ArgumentException(
                "Effective-cost state and value are inconsistent.")
        };
        return new CompleteLoadoutReferenceItem(
            SkillId,
            category,
            direction,
            cost,
            RoleIntents.Select(item => item.ToDomain()));
    }
}

public sealed record CompleteLoadoutRoleIntentApiRequest
{
    public CompleteLoadoutRoleIntentKind Kind { get; init; }

    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string Code { get; init; } = string.Empty;

    public SkillCategory? ContributionCategory { get; init; }

    public TacticalRoleKind? TacticalRoleKind { get; init; }

    [StringLength(160, MinimumLength = 1)]
    public string? TacticalRoleCode { get; init; }

    internal CompleteLoadoutRoleIntent ToDomain()
    {
        if (!Enum.IsDefined(Kind))
        {
            throw new ArgumentException("A role-intent kind is invalid.");
        }

        return Kind switch
        {
            CompleteLoadoutRoleIntentKind.Tactical when
                TacticalRoleKind.HasValue
                && TacticalRoleCode is not null =>
                CompleteLoadoutRoleIntent.Tactical(
                    Code,
                    new TacticalRoleIdentity(
                        TacticalRoleKind.Value,
                        TacticalRoleCode)),
            CompleteLoadoutRoleIntentKind.CategoryCapacity when
                ContributionCategory.HasValue =>
                CompleteLoadoutRoleIntent.CategoryCapacity(
                    Code,
                    ContributionCategory.Value),
            CompleteLoadoutRoleIntentKind.UniversalCapacity =>
                CompleteLoadoutRoleIntent.UniversalCapacity(Code),
            CompleteLoadoutRoleIntentKind.ReferenceParityOnly =>
                CompleteLoadoutRoleIntent.ReferenceParityOnly(Code),
            _ => throw new ArgumentException(
                "A role intent is missing its required typed target.")
        };
    }
}

public sealed record CompleteLoadoutBudgetApiRequest
{
    public CompleteLoadoutBudgetTargetState State { get; init; }

    public int? Used { get; init; }

    public int? Capacity { get; init; }

    internal CompleteLoadoutBudgetTarget ToDomain() => State switch
    {
        CompleteLoadoutBudgetTargetState.Known when
            Used.HasValue && Capacity.HasValue =>
            CompleteLoadoutBudgetTarget.Known(Used.Value, Capacity.Value),
        CompleteLoadoutBudgetTargetState.Unavailable when
            !Used.HasValue && !Capacity.HasValue =>
            CompleteLoadoutBudgetTarget.Unavailable(),
        _ => throw new ArgumentException(
            "A displayed-budget state is inconsistent with its values.")
    };
}

public sealed record CompleteLoadoutUniversalApiRequest
{
    public CompleteLoadoutUniversalTargetState State { get; init; }

    public int? TotalSlots { get; init; }

    public int? Attack { get; init; }

    public int? Agility { get; init; }

    public int? Defense { get; init; }

    public int? Assistance { get; init; }

    internal CompleteLoadoutUniversalTarget ToDomain() => State switch
    {
        CompleteLoadoutUniversalTargetState.Known when
            TotalSlots.HasValue
            && Attack.HasValue
            && Agility.HasValue
            && Defense.HasValue
            && Assistance.HasValue =>
            CompleteLoadoutUniversalTarget.Known(new GenericSlotAllocation(
                TotalSlots.Value,
                Attack.Value,
                Agility.Value,
                Defense.Value,
                Assistance.Value)),
        CompleteLoadoutUniversalTargetState.Unavailable when
            !TotalSlots.HasValue
            && !Attack.HasValue
            && !Agility.HasValue
            && !Defense.HasValue
            && !Assistance.HasValue =>
            CompleteLoadoutUniversalTarget.Unavailable(),
        _ => throw new ArgumentException(
            "A universal-allocation state is inconsistent with its values.")
    };
}

public sealed record TacticalSearchBoundsApiRequest
{
    public int MaximumOptions { get; init; } = 16;

    public int MaximumExploredCombinations { get; init; } = 65_536;

    public int MaximumElapsedMilliseconds { get; init; } = 2_000;

    public int MaximumResults { get; init; } = 256;

    internal TacticalSearchBounds ToDomain() => new(
        MaximumOptions,
        MaximumExploredCombinations,
        TimeSpan.FromMilliseconds(MaximumElapsedMilliseconds),
        MaximumResults);
}
