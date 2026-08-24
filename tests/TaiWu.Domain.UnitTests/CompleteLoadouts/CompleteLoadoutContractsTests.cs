using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.TacticalCombat;
using Xunit;

namespace TaiWu.Domain.UnitTests.CompleteLoadouts;

public sealed class CompleteLoadoutContractsTests
{
    [Fact]
    public void Reference_is_immutable_canonical_and_semantically_equal()
    {
        var first = Reference(reverseInput: false);
        var second = Reference(reverseInput: true);

        Assert.Equal(first, second);
        Assert.Equal(first.Fingerprint, second.Fingerprint);
        Assert.Matches("^[0-9A-F]{64}$", first.Fingerprint);
        Assert.Equal(
            Enum.GetValues<SkillCategory>(),
            first.Categories.Select(item => item.Category));
        Assert.Equal(
            [0, 100, 200, 300, 400],
            first.Items.Select(item => item.SkillId));
        Assert.Equal(
            CompleteLoadoutReferenceSourceKind.VerifiedTargetObjective,
            first.Source.Kind);
        Assert.Equal(
            CompleteLoadoutPreparationHorizon.VerifiedManualPreparation,
            first.PreparationHorizon);
    }

    [Fact]
    public void Reference_fingerprint_changes_with_semantic_direction_and_source()
    {
        var baseline = Reference();
        var direction = Reference(
            attackDirection: CompleteLoadoutDirectionRequirement.Exact(
                PracticeDirection.Direct));
        var source = Reference(
            source: new CompleteLoadoutReferenceSource(
                CompleteLoadoutReferenceSourceKind.SanitizedScenarioFixture,
                "E9-REF-SYN-EXACT-001",
                "2"));

        Assert.NotEqual(baseline.Fingerprint, direction.Fingerprint);
        Assert.NotEqual(baseline.Fingerprint, source.Fingerprint);
        Assert.DoesNotContain("2026", baseline.Fingerprint);
    }

    [Fact]
    public void Reference_source_kinds_are_distinct_semantic_inputs()
    {
        var kinds = Enum.GetValues<CompleteLoadoutReferenceSourceKind>();
        var references = kinds.Select(kind => Reference(
            source: new CompleteLoadoutReferenceSource(
                kind,
                "E9-REFERENCE-001",
                "1")))
            .ToArray();

        Assert.Equal(kinds, references.Select(item => item.Source.Kind));
        Assert.Equal(
            kinds.Length,
            references.Select(item => item.Fingerprint).Distinct().Count());
    }

    [Fact]
    public void Optional_empty_and_unknown_reference_values_are_typed()
    {
        var categories = Categories(
            CompleteLoadoutDirectionRequirement.Unknown(),
            unknownAttackCost: true).ToList();
        categories[(int)SkillCategory.Assistance] =
            new CompleteLoadoutCategoryObjective(
                SkillCategory.Assistance,
                CompleteLoadoutCategoryRequirement.Optional,
                [],
                CompleteLoadoutBudgetTarget.Unavailable());

        var reference = new CompleteLoadoutReference(
            Source(),
            CompleteLoadoutPreparationHorizon.ReadyNowOnly,
            categories,
            CompleteLoadoutUniversalTarget.Unavailable());

        Assert.Empty(reference[SkillCategory.Assistance].Items);
        Assert.Equal(
            CompleteLoadoutCategoryRequirement.Optional,
            reference[SkillCategory.Assistance].Requirement);
        Assert.Equal(
            CompleteLoadoutDirectionRequirementState.Unknown,
            reference[SkillCategory.Attack].Items[0].Direction.State);
        Assert.Equal(
            CompleteLoadoutEffectiveCostState.Unknown,
            reference[SkillCategory.Attack].Items[0].EffectiveCost.State);
        Assert.Equal(
            CompleteLoadoutUniversalTargetState.Unavailable,
            reference.UniversalTarget.State);
    }

    [Fact]
    public void Reference_rejects_invalid_identity_cost_budget_and_size()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Item(
                999,
                (SkillCategory)99,
                CompleteLoadoutDirectionRequirement.AnyVerified()));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CompleteLoadoutDirectionRequirement.Exact(
                (PracticeDirection)99));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CompleteLoadoutEffectiveCostExpectation.Known(0));
        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutCategoryObjective(
                SkillCategory.Attack,
                CompleteLoadoutCategoryRequirement.Required,
                [Item(
                    100,
                    SkillCategory.Attack,
                    CompleteLoadoutDirectionRequirement.AnyVerified())],
                CompleteLoadoutBudgetTarget.Known(2, 3)));
        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutReference(
                Source(),
                CompleteLoadoutPreparationHorizon.ReadyNowOnly,
                Categories(),
                Universal(),
                new CompleteLoadoutReferenceLimits(maximumItems: 4)));
        Assert.Throws<ArgumentException>(() =>
            new GenericSlotAllocation(3, 1, 1, 1, 1));
    }

    [Fact]
    public void Reference_rejects_duplicate_categories_and_skills()
    {
        var categories = Categories().ToArray();
        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutReference(
                Source(),
                CompleteLoadoutPreparationHorizon.ReadyNowOnly,
                categories.Concat([categories[0]]),
                Universal()));

        categories[(int)SkillCategory.Assistance] = Category(
            SkillCategory.Assistance,
            skillId: 100);
        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutReference(
                Source(),
                CompleteLoadoutPreparationHorizon.ReadyNowOnly,
                categories,
                Universal()));
    }

    [Theory]
    [InlineData(CompleteLoadoutFeasibilityStatus.Satisfied)]
    [InlineData(CompleteLoadoutFeasibilityStatus.Unsatisfied)]
    [InlineData(CompleteLoadoutFeasibilityStatus.Unknown)]
    [InlineData(CompleteLoadoutFeasibilityStatus.Unsupported)]
    [InlineData(CompleteLoadoutFeasibilityStatus.Conflicting)]
    public void Feasibility_preserves_all_typed_statuses(
        CompleteLoadoutFeasibilityStatus status)
    {
        var reference = Reference();
        var feasibility = Feasibility(reference, status);

        Assert.Equal(status, feasibility.OverallStatus);
        Assert.Equal(reference.Fingerprint, feasibility.ReferenceFingerprint);
        Assert.Matches("^[0-9A-F]{64}$", feasibility.Fingerprint);
    }

    [Fact]
    public void Feasibility_order_is_canonical_and_conflict_has_precedence()
    {
        var reference = Reference();
        var first = new CompleteLoadoutReferenceFeasibility(
            reference.Fingerprint,
            [
                new("Z_FACT", CompleteLoadoutFeasibilityStatus.Satisfied),
                new("A_FACT", CompleteLoadoutFeasibilityStatus.Conflicting)
            ]);
        var second = new CompleteLoadoutReferenceFeasibility(
            reference.Fingerprint,
            first.Facts.Reverse());

        Assert.Equal(first, second);
        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Conflicting,
            first.OverallStatus);
        Assert.Equal(["A_FACT", "Z_FACT"],
            first.Facts.Select(item => item.Code));
    }

    [Fact]
    public void Feasibility_fact_types_limitation_and_all_affected_items()
    {
        var fact = new CompleteLoadoutFeasibilityFact(
            "DIRECTION_UNKNOWN",
            CompleteLoadoutFeasibilityStatus.Unknown,
            SkillCategory.Attack,
            referenceSkillId: 100,
            evidenceReferences: ["save:direction"],
            gateKind: CompleteLoadoutHardGateKind.Direction);

        Assert.Equal(
            CompleteLoadoutFeasibilityLimitationKind.MissingEvidence,
            fact.LimitationKind);
        Assert.Equal("DIRECTION_UNKNOWN", fact.LimitationCode);
        Assert.Equal([100], fact.AffectedReferenceSkillIds);
        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutFeasibilityFact(
                "DUPLICATE_AFFECTED_ITEM",
                CompleteLoadoutFeasibilityStatus.Unknown,
                referenceSkillId: 100,
                affectedReferenceSkillIds: [100]));

        var reference = Reference();
        var feasibility = new CompleteLoadoutReferenceFeasibility(
            reference.Fingerprint,
            [new CompleteLoadoutFeasibilityFact(
                "FOREIGN_AFFECTED_ITEM",
                CompleteLoadoutFeasibilityStatus.Unknown,
                affectedReferenceSkillIds: [999])]);
        Assert.Throws<ArgumentException>(() => new CompleteLoadoutResult(
            reference,
            feasibility,
            CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
            CompleteLoadoutExecutionReadiness.NotFeasible(),
            null,
            [],
            CompleteLoadoutSearchCompleteness.Exhaustive()));
    }

    [Fact]
    public void Selected_loadout_contains_all_categories_roles_and_unused_capacity()
    {
        var selected = SelectedLoadout(reverseInput: true);
        var repeated = SelectedLoadout(reverseInput: false);

        Assert.Equal(selected, repeated);
        Assert.Equal(
            Enum.GetValues<SkillCategory>(),
            selected.Categories.Select(item => item.Category));
        Assert.Equal(5, selected.Skills.Length);
        Assert.Equal(8, selected.UniversalAllocation.TotalSlots);
        Assert.Equal(300, selected.ActiveDefense.SkillId);
        Assert.Equal(200, selected.ActiveAgility.SkillId);
        Assert.Equal(
            [0, 2, 2, 2, 2],
            selected.UnusedCapacity.Select(item => item.Value));
        Assert.Equal(2, selected.TacticalCoverage.Length);
        Assert.Matches("^[0-9A-F]{64}$", selected.Fingerprint);
    }

    [Fact]
    public void Selected_and_search_fingerprints_include_selection_facts()
    {
        var baseline = SelectedLoadout();
        var changedDirection = SelectedLoadout(
            attackDirection: PracticeDirection.Direct);
        var exhaustive = CompleteLoadoutSearchCompleteness.Exhaustive();
        var bounded = CompleteLoadoutSearchCompleteness.Bounded(
            "EXPLORATION_LIMIT");

        Assert.NotEqual(baseline.Fingerprint, changedDirection.Fingerprint);
        Assert.NotEqual(exhaustive.Fingerprint, bounded.Fingerprint);
        Assert.NotEqual(
            CompleteLoadoutExecutionReadiness.ReadyNow().Fingerprint,
            CompleteLoadoutExecutionReadiness.AfterPreparation(
                [new CompleteLoadoutManualPreparationStep(
                    "PREPARE_DIRECTION",
                    100,
                    PracticeDirection.Direct)]).Fingerprint);
    }

    [Fact]
    public void Selected_loadout_rejects_budget_and_active_role_contradictions()
    {
        var categories = SelectedCategories().ToArray();
        var badBudgets = Budgets(attackUsed: 2);
        Assert.Throws<ArgumentException>(() =>
            new CompleteSelectedLoadout(
                categories,
                badBudgets,
                Allocation(),
                DefenseChoice(),
                AgilityChoice()));

        Assert.Throws<ArgumentException>(() =>
            new CompleteSelectedLoadout(
                categories,
                Budgets(),
                Allocation(),
                CompleteLoadoutActiveRoleChoice.Selected(
                    CompleteLoadoutActiveRoleKind.Defense,
                    200),
                AgilityChoice()));
    }

    [Fact]
    public void Deviation_factories_cover_every_kind_and_reject_false_changes()
    {
        var reference = Reference();
        var selected = SelectedLoadout();
        var attackReference = reference[SkillCategory.Attack].Items[0];
        var attackSelected = selected[SkillCategory.Attack].Skills[0];
        var changedDirection = new CompleteLoadoutSelectedSkill(
            100,
            SkillCategory.Attack,
            PracticeDirection.Direct,
            1);
        var changedCost = new CompleteLoadoutSelectedSkill(
            100,
            SkillCategory.Attack,
            PracticeDirection.Reverse,
            2);

        var deviations = new[]
        {
            CompleteLoadoutDeviation.ExactMatch(
                attackReference,
                attackSelected),
            CompleteLoadoutDeviation.DirectionChange(
                attackReference,
                changedDirection,
                "DIRECTION_CHANGE"),
            CompleteLoadoutDeviation.Replacement(
                attackReference,
                new CompleteLoadoutSelectedSkill(
                    101,
                    SkillCategory.Attack,
                    PracticeDirection.Reverse,
                    1),
                "REPLACEMENT"),
            CompleteLoadoutDeviation.Omission(
                attackReference,
                "OMISSION"),
            CompleteLoadoutDeviation.SelectedExtra(
                new CompleteLoadoutSelectedSkill(
                    101,
                    SkillCategory.Attack,
                    PracticeDirection.Reverse,
                    1),
                "EXTRA"),
            CompleteLoadoutDeviation.EffectiveCostChange(
                attackReference,
                changedCost,
                "COST_CHANGE"),
            CompleteLoadoutDeviation.UniversalAllocationChange(
                Universal(),
                new GenericSlotAllocation(8, 1, 3, 2, 2),
                "UNIVERSAL_CHANGE"),
            CompleteLoadoutDeviation.CategoryCapacityChange(
                SkillCategory.Attack,
                CompleteLoadoutBudgetTarget.Known(1, 3),
                new SlotBudget(SkillCategory.Attack, 1, 4),
                "CAPACITY_CHANGE"),
            CompleteLoadoutDeviation.UnresolvedEvidence(
                CompleteLoadoutFeasibilityStatus.Unknown,
                "UNRESOLVED",
                SkillCategory.Attack,
                attackReference)
        };

        Assert.Equal(
            Enum.GetValues<CompleteLoadoutDeviationKind>(),
            deviations.Select(item => item.Kind));
        Assert.Throws<ArgumentException>(() =>
            CompleteLoadoutDeviation.DirectionChange(
                attackReference,
                attackSelected,
                "NOT_CHANGED"));
        Assert.Throws<ArgumentException>(() =>
            CompleteLoadoutDeviation.UnresolvedEvidence(
                CompleteLoadoutFeasibilityStatus.Unsatisfied,
                "NOT_UNRESOLVED"));
    }

    [Fact]
    public void Exact_result_requires_full_matches_and_is_semantically_equal()
    {
        var reference = Reference();
        var selected = SelectedLoadout();
        var first = ExactResult(reference, selected, reverseDeviations: false);
        var second = ExactResult(reference, selected, reverseDeviations: true);

        Assert.Equal(first, second);
        Assert.Equal(
            CompleteLoadoutSelectionMode.ExactReference,
            first.SelectionMode);
        Assert.True(first.ExecutionReadiness.EffectsAvailableNow);
        Assert.Equal(reference.Items.Length, first.Deviations.Length);
    }

    [Fact]
    public void Closest_result_keeps_selection_and_readiness_independent()
    {
        var reference = Reference();
        var selected = SelectedLoadout(attackDirection: PracticeDirection.Direct);
        var attackReference = reference[SkillCategory.Attack].Items[0];
        var attackSelected = selected[SkillCategory.Attack].Skills[0];
        var readiness = CompleteLoadoutExecutionReadiness.AfterPreparation(
            [new CompleteLoadoutManualPreparationStep(
                "PREPARE_DIRECTION",
                100,
                PracticeDirection.Direct)]);

        var result = new CompleteLoadoutResult(
            reference,
            Feasibility(
                reference,
                CompleteLoadoutFeasibilityStatus.Unsatisfied),
            CompleteLoadoutSelectionMode.ClosestFeasible,
            readiness,
            selected,
            [CompleteLoadoutDeviation.DirectionChange(
                attackReference,
                attackSelected,
                "DIRECTION_CHANGE")],
            CompleteLoadoutSearchCompleteness.Bounded("OPTION_LIMIT"));

        Assert.Equal(
            CompleteLoadoutSelectionMode.ClosestFeasible,
            result.SelectionMode);
        Assert.Equal(
            CompleteLoadoutExecutionReadinessState
                .FeasibleAfterManualPreparation,
            result.ExecutionReadiness.State);
        Assert.False(result.ExecutionReadiness.EffectsAvailableNow);
        Assert.False(result.SearchCompleteness.IsExhaustive);
    }

    [Fact]
    public void Selection_modes_reject_contradictory_result_states()
    {
        var reference = Reference();
        var selected = SelectedLoadout();
        var satisfied = Feasibility(
            reference,
            CompleteLoadoutFeasibilityStatus.Satisfied);
        var unsatisfied = Feasibility(
            reference,
            CompleteLoadoutFeasibilityStatus.Unsatisfied);

        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutResult(
                reference,
                satisfied,
                CompleteLoadoutSelectionMode.ExactReference,
                CompleteLoadoutExecutionReadiness.ReadyNow(),
                null,
                [],
                CompleteLoadoutSearchCompleteness.Exhaustive()));
        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutResult(
                reference,
                satisfied,
                CompleteLoadoutSelectionMode.ClosestFeasible,
                CompleteLoadoutExecutionReadiness.ReadyNow(),
                selected,
                [CompleteLoadoutDeviation.SelectedExtra(
                    selected.Skills[0],
                    "EXTRA")],
                CompleteLoadoutSearchCompleteness.Exhaustive()));
        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutResult(
                reference,
                unsatisfied,
                CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
                CompleteLoadoutExecutionReadiness.ReadyNow(),
                null,
                [],
                CompleteLoadoutSearchCompleteness.Exhaustive()));
    }

    [Fact]
    public void No_feasible_result_has_no_selected_loadout_or_current_effects()
    {
        var reference = Reference();
        var result = new CompleteLoadoutResult(
            reference,
            Feasibility(
                reference,
                CompleteLoadoutFeasibilityStatus.Unsupported),
            CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
            CompleteLoadoutExecutionReadiness.NotFeasible(),
            null,
            [CompleteLoadoutDeviation.Omission(
                reference[SkillCategory.Attack].Items[0],
                "UNSUPPORTED_DIRECTION")],
            CompleteLoadoutSearchCompleteness.Cancelled());

        Assert.Null(result.SelectedLoadout);
        Assert.False(result.ExecutionReadiness.EffectsAvailableNow);
        Assert.Equal(
            CompleteLoadoutExecutionReadinessState.NotFeasible,
            result.ExecutionReadiness.State);
        Assert.Equal(
            CompleteLoadoutSearchCompletenessState.Cancelled,
            result.SearchCompleteness.State);
    }

    [Fact]
    public void Multiple_unresolved_reasons_are_preserved_and_exact_duplicates_fail()
    {
        var reference = Reference();
        var item = reference[SkillCategory.Attack].Items[0];
        var direction = CompleteLoadoutDeviation.UnresolvedEvidence(
            CompleteLoadoutFeasibilityStatus.Unknown,
            "DIRECTION_UNKNOWN",
            referenceItem: item);
        var resource = CompleteLoadoutDeviation.UnresolvedEvidence(
            CompleteLoadoutFeasibilityStatus.Unsupported,
            "RESOURCE_UNSUPPORTED",
            referenceItem: item);

        var result = new CompleteLoadoutResult(
            reference,
            Feasibility(
                reference,
                CompleteLoadoutFeasibilityStatus.Unknown),
            CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
            CompleteLoadoutExecutionReadiness.NotFeasible(),
            null,
            [resource, direction],
            CompleteLoadoutSearchCompleteness.Exhaustive());

        Assert.Equal(2, result.Deviations.Length);
        Assert.Contains(
            result.Deviations,
            deviation => deviation.ReasonCode == "DIRECTION_UNKNOWN");
        Assert.Contains(
            result.Deviations,
            deviation => deviation.ReasonCode == "RESOURCE_UNSUPPORTED");
        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutResult(
                reference,
                Feasibility(
                    reference,
                    CompleteLoadoutFeasibilityStatus.Unknown),
                CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
                CompleteLoadoutExecutionReadiness.NotFeasible(),
                null,
                [direction, direction],
                CompleteLoadoutSearchCompleteness.Exhaustive()));
        Assert.Throws<ArgumentException>(() =>
            CompleteLoadoutExecutionReadiness.AfterPreparation(
            [
                new CompleteLoadoutManualPreparationStep(
                    "PREPARE_DIRECTION",
                    100,
                    PracticeDirection.Direct,
                    ["evidence:first"]),
                new CompleteLoadoutManualPreparationStep(
                    "PREPARE_DIRECTION",
                    100,
                    PracticeDirection.Direct,
                    ["evidence:second"])
            ]));
    }

    [Fact]
    public void Ready_now_only_reference_rejects_preparation_dependent_result()
    {
        var reference = Reference(
            horizon: CompleteLoadoutPreparationHorizon.ReadyNowOnly);
        var selected = SelectedLoadout(attackDirection: PracticeDirection.Direct);

        Assert.Throws<ArgumentException>(() =>
            new CompleteLoadoutResult(
                reference,
                Feasibility(
                    reference,
                    CompleteLoadoutFeasibilityStatus.Unsatisfied),
                CompleteLoadoutSelectionMode.ClosestFeasible,
                CompleteLoadoutExecutionReadiness.AfterPreparation(
                    [new CompleteLoadoutManualPreparationStep(
                        "PREPARE_DIRECTION",
                        100,
                        PracticeDirection.Direct)]),
                selected,
                [CompleteLoadoutDeviation.DirectionChange(
                    reference[SkillCategory.Attack].Items[0],
                    selected[SkillCategory.Attack].Skills[0],
                    "DIRECTION_CHANGE")],
                CompleteLoadoutSearchCompleteness.Exhaustive()));
    }

    private static CompleteLoadoutResult ExactResult(
        CompleteLoadoutReference reference,
        CompleteSelectedLoadout selected,
        bool reverseDeviations)
    {
        var deviations = reference.Items.Select(expected =>
            CompleteLoadoutDeviation.ExactMatch(
                expected,
                selected.Skills.Single(actual =>
                    actual.SkillId == expected.SkillId)))
            .ToArray();
        if (reverseDeviations)
        {
            Array.Reverse(deviations);
        }

        return new CompleteLoadoutResult(
            reference,
            Feasibility(
                reference,
                CompleteLoadoutFeasibilityStatus.Satisfied),
            CompleteLoadoutSelectionMode.ExactReference,
            CompleteLoadoutExecutionReadiness.ReadyNow(),
            selected,
            deviations,
            CompleteLoadoutSearchCompleteness.Exhaustive());
    }

    private static CompleteLoadoutReferenceFeasibility Feasibility(
        CompleteLoadoutReference reference,
        CompleteLoadoutFeasibilityStatus status) => new(
            reference.Fingerprint,
            [new CompleteLoadoutFeasibilityFact(
                "ALL_GATES",
                status,
                evidenceReferences: ["evidence:reference"])]);

    private static CompleteLoadoutReference Reference(
        bool reverseInput = false,
        CompleteLoadoutDirectionRequirement? attackDirection = null,
        CompleteLoadoutReferenceSource? source = null,
        CompleteLoadoutPreparationHorizon horizon =
            CompleteLoadoutPreparationHorizon.VerifiedManualPreparation)
    {
        var categories = Categories(
            attackDirection
                ?? CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse))
            .ToArray();
        if (reverseInput)
        {
            Array.Reverse(categories);
        }

        return new CompleteLoadoutReference(
            source ?? Source(),
            horizon,
            categories,
            Universal());
    }

    private static CompleteLoadoutReferenceSource Source() => new(
        CompleteLoadoutReferenceSourceKind.VerifiedTargetObjective,
        "E9-REFERENCE-001",
        "1.0.0+CURRENT");

    private static IEnumerable<CompleteLoadoutCategoryObjective> Categories(
        CompleteLoadoutDirectionRequirement? attackDirection = null,
        bool unknownAttackCost = false) =>
    [
        Category(SkillCategory.Neigong, 0),
        Category(
            SkillCategory.Attack,
            100,
            attackDirection,
            unknownAttackCost),
        Category(SkillCategory.Agility, 200),
        Category(SkillCategory.Defense, 300),
        Category(SkillCategory.Assistance, 400)
    ];

    private static CompleteLoadoutCategoryObjective Category(
        SkillCategory category,
        int skillId,
        CompleteLoadoutDirectionRequirement? direction = null,
        bool unknownCost = false)
    {
        var actualDirection = direction ?? category switch
        {
            SkillCategory.Neigong =>
                CompleteLoadoutDirectionRequirement.AnyVerified(),
            SkillCategory.Defense or SkillCategory.Assistance =>
                CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Direct),
            _ => CompleteLoadoutDirectionRequirement.Exact(
                PracticeDirection.Reverse)
        };
        var item = new CompleteLoadoutReferenceItem(
            skillId,
            category,
            actualDirection,
            unknownCost
                ? CompleteLoadoutEffectiveCostExpectation.Unknown()
                : CompleteLoadoutEffectiveCostExpectation.Known(1),
            [category == SkillCategory.Neigong
                ? CompleteLoadoutRoleIntent.UniversalCapacity(
                    "UNIVERSAL_CAPACITY")
                : CompleteLoadoutRoleIntent.ReferenceParityOnly(
                    "REFERENCE_PARITY")]);
        return new CompleteLoadoutCategoryObjective(
            category,
            CompleteLoadoutCategoryRequirement.Required,
            [item],
            unknownCost
                ? CompleteLoadoutBudgetTarget.Unavailable()
                : CompleteLoadoutBudgetTarget.Known(
                    1,
                    category == SkillCategory.Neigong ? 1 : 3));
    }

    private static CompleteLoadoutReferenceItem Item(
        int skillId,
        SkillCategory category,
        CompleteLoadoutDirectionRequirement direction) => new(
            skillId,
            category,
            direction,
            CompleteLoadoutEffectiveCostExpectation.Known(1),
            [CompleteLoadoutRoleIntent.ReferenceParityOnly(
                "REFERENCE_PARITY")]);

    private static CompleteLoadoutUniversalTarget Universal() =>
        CompleteLoadoutUniversalTarget.Known(Allocation());

    private static GenericSlotAllocation Allocation() =>
        new(8, 2, 2, 2, 2);

    private static CompleteSelectedLoadout SelectedLoadout(
        bool reverseInput = false,
        PracticeDirection attackDirection = PracticeDirection.Reverse)
    {
        var categories = SelectedCategories(attackDirection).ToArray();
        if (reverseInput)
        {
            Array.Reverse(categories);
        }

        return new CompleteSelectedLoadout(
            categories,
            Budgets(),
            Allocation(),
            DefenseChoice(),
            AgilityChoice(),
            [
                new CompleteLoadoutTacticalRoleCoverage(
                    new TacticalRoleIdentity(
                        TacticalRoleKind.Mitigation,
                        "DEFENSE_PRIMARY"),
                    CompleteLoadoutFeasibilityStatus.Satisfied,
                    [300]),
                new CompleteLoadoutTacticalRoleCoverage(
                    new TacticalRoleIdentity(
                        TacticalRoleKind.Mitigation,
                        "AGILITY_PRIMARY"),
                    CompleteLoadoutFeasibilityStatus.Satisfied,
                    [200])
            ]);
    }

    private static IEnumerable<CompleteLoadoutCategorySelection>
        SelectedCategories(
            PracticeDirection attackDirection = PracticeDirection.Reverse) =>
    [
        new(
            SkillCategory.Neigong,
            [new CompleteLoadoutSelectedSkill(
                0,
                SkillCategory.Neigong,
                PracticeDirection.Neutral,
                1)]),
        new(
            SkillCategory.Attack,
            [new CompleteLoadoutSelectedSkill(
                100,
                SkillCategory.Attack,
                attackDirection,
                1)]),
        new(
            SkillCategory.Agility,
            [new CompleteLoadoutSelectedSkill(
                200,
                SkillCategory.Agility,
                PracticeDirection.Reverse,
                1,
                [new CompleteLoadoutRoleAssignment(
                    new TacticalRoleIdentity(
                        TacticalRoleKind.Mitigation,
                        "AGILITY_PRIMARY"),
                    TacticalRoleUseKind.ActiveAgility)])]),
        new(
            SkillCategory.Defense,
            [new CompleteLoadoutSelectedSkill(
                300,
                SkillCategory.Defense,
                PracticeDirection.Direct,
                1,
                [new CompleteLoadoutRoleAssignment(
                    new TacticalRoleIdentity(
                        TacticalRoleKind.Mitigation,
                        "DEFENSE_PRIMARY"),
                    TacticalRoleUseKind.ActiveDefense)])]),
        new(
            SkillCategory.Assistance,
            [new CompleteLoadoutSelectedSkill(
                400,
                SkillCategory.Assistance,
                PracticeDirection.Direct,
                1)])
    ];

    private static SlotBudgetSet Budgets(int attackUsed = 1) => new(
    [
        new SlotBudget(SkillCategory.Neigong, 1, 1),
        new SlotBudget(SkillCategory.Attack, attackUsed, 3),
        new SlotBudget(SkillCategory.Agility, 1, 3),
        new SlotBudget(SkillCategory.Defense, 1, 3),
        new SlotBudget(SkillCategory.Assistance, 1, 3)
    ]);

    private static CompleteLoadoutActiveRoleChoice DefenseChoice() =>
        CompleteLoadoutActiveRoleChoice.Selected(
            CompleteLoadoutActiveRoleKind.Defense,
            300);

    private static CompleteLoadoutActiveRoleChoice AgilityChoice() =>
        CompleteLoadoutActiveRoleChoice.Selected(
            CompleteLoadoutActiveRoleKind.Agility,
            200);
}
