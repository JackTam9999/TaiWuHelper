using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.TacticalCombat;
using Xunit;

namespace TaiWu.Domain.UnitTests.CompleteLoadouts;

public sealed class CompleteLoadoutExactReferenceEvaluatorTests
{
    private static readonly TacticalCombatRuleSet Rules =
        VerifiedTacticalCombatRuleSets.HistoricalMagicSound;

    [Fact]
    public void Exact_reference_is_ready_now_without_general_discovery()
    {
        var fixture = Fixture();

        Assert.Throws<ArgumentException>(() =>
            TacticalCandidateDiscovery.Discover(
                fixture.Player,
                fixture.Context,
                fixture.Resolution,
                new TacticalCandidateDiscoveryLimits(maxLearnedSkills: 1),
                TestContext.Current.CancellationToken));

        var result = Evaluate(fixture);

        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            result.Feasibility.OverallStatus);
        Assert.Equal(
            CompleteLoadoutExecutionReadinessState.ReadyNow,
            result.ExecutionReadiness.State);
        Assert.Equal(5, result.ResolvedSkills.Length);
        Assert.NotNull(result.DerivedBudgets);
        Assert.Contains(
            result.Feasibility.Facts,
            fact => fact.Code == "COUPLED_UNIVERSAL_TOTAL_VERIFIED"
                && fact.GateKind
                    == CompleteLoadoutHardGateKind.InnerPowerContribution);
    }

    [Fact]
    public void Immediate_exact_breakthrough_is_preparation_not_current_effect()
    {
        var skills = DefaultSkills().ToArray();
        skills[1] = Skill(
            101,
            SkillCategory.Attack,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                isBrokenOut: false,
                canBreakthroughNow: true,
                availableDirections: [PracticeDirection.Reverse]));
        var fixture = Fixture(
            skills,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });

        var result = Evaluate(fixture);

        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            result.Feasibility.OverallStatus);
        Assert.Equal(
            CompleteLoadoutExecutionReadinessState
                .FeasibleAfterManualPreparation,
            result.ExecutionReadiness.State);
        Assert.False(result.ExecutionReadiness.EffectsAvailableNow);
        var step = Assert.Single(result.ExecutionReadiness.PreparationSteps);
        Assert.Equal(101, step.SkillId);
        Assert.Equal(PracticeDirection.Reverse, step.RequiredDirection);
        var fact = Assert.Single(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 101
                && item.Code
                    == "IMMEDIATE_BREAKTHROUGH_DIRECTION_CONFIRMED");
        Assert.Equal(
            CompleteLoadoutFeasibilityLimitationKind.ManualPreparation,
            fact.LimitationKind);
        Assert.Equal(
            "EFFECT_UNAVAILABLE_UNTIL_BREAKTHROUGH",
            fact.LimitationCode);
    }

    [Fact]
    public void Ready_now_horizon_rejects_an_unfinished_breakthrough()
    {
        var skills = DefaultSkills().ToArray();
        skills[1] = Skill(
            101,
            SkillCategory.Attack,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                isBrokenOut: false,
                canBreakthroughNow: true,
                availableDirections: [PracticeDirection.Reverse]));
        var fixture = Fixture(
            skills,
            CompleteLoadoutPreparationHorizon.ReadyNowOnly,
            new Dictionary<int, CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });

        var result = Evaluate(fixture);

        Assert.Equal(
            CompleteLoadoutExecutionReadinessState.NotFeasible,
            result.ExecutionReadiness.State);
        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 101
                && item.Status == CompleteLoadoutFeasibilityStatus.Unsatisfied
                && item.Code
                    == "BREAKTHROUGH_OUTSIDE_PREPARATION_HORIZON");
    }

    [Theory]
    [InlineData(false, false, "BREAKTHROUGH_NOT_IMMEDIATELY_AVAILABLE")]
    [InlineData(true, true, "REQUESTED_BREAKTHROUGH_DIRECTION_UNAVAILABLE")]
    public void Future_or_wrong_breakthrough_cannot_satisfy_exact_direction(
        bool canBreakthroughNow,
        bool directAvailable,
        string expectedCode)
    {
        var skills = DefaultSkills().ToArray();
        skills[1] = Skill(
            101,
            SkillCategory.Attack,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                isBrokenOut: false,
                canBreakthroughNow,
                availableDirections: directAvailable
                    ? [PracticeDirection.Direct]
                    : []));
        var fixture = Fixture(
            skills,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });

        var result = Evaluate(fixture);

        Assert.Equal(
            CompleteLoadoutExecutionReadinessState.NotFeasible,
            result.ExecutionReadiness.State);
        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 101
                && item.Code == expectedCode
                && item.Status
                    == CompleteLoadoutFeasibilityStatus.Unsatisfied);
        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 101
                && item.GateKind
                    == CompleteLoadoutHardGateKind.EffectiveCost
                && item.Code == "EFFECTIVE_COST_VERIFIED");
        Assert.DoesNotContain(
            result.ResolvedSkills,
            item => item.SkillId == 101);
    }

    [Fact]
    public void Raw_neutral_direction_remains_distinct_from_direct_and_reverse()
    {
        var skills = DefaultSkills().ToArray();
        skills[0] = Skill(
            100,
            SkillCategory.Neigong,
            direction: PracticeDirection.Neutral);
        var fixture = Fixture(
            skills,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [100] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Neutral)
            });

        var result = Evaluate(fixture);

        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            result.Feasibility.OverallStatus);
        Assert.Equal(
            PracticeDirection.Neutral,
            result.ResolvedSkills.Single(item => item.SkillId == 100)
                .Direction);
        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 100
                && item.Code == "ACTIVE_DIRECTION_CONFIRMED");
    }

    [Fact]
    public void Unsupported_source_version_is_not_downgraded_to_unknown()
    {
        var fixture = Fixture(gameDataVersion: "1.0.0+unsupported");

        var result = Evaluate(fixture);

        var fact = Assert.Single(
            result.Feasibility.Facts,
            item => item.GateKind
                == CompleteLoadoutHardGateKind.SupportedSourceVersion);
        Assert.Equal(CompleteLoadoutFeasibilityStatus.Unsupported, fact.Status);
        Assert.Equal(
            CompleteLoadoutFeasibilityLimitationKind.UnsupportedEvidence,
            fact.LimitationKind);
        Assert.Equal(fixture.Reference.Items.Length,
            fact.AffectedReferenceSkillIds.Length);
    }

    [Fact]
    public void Active_use_backlash_rejects_skill_but_not_equipped_inner_power()
    {
        var skills = DefaultSkills().ToArray();
        skills[1] = Skill(
            604,
            SkillCategory.Attack,
            direction: PracticeDirection.Reverse,
            gridCost: 3,
            mastered: true,
            reverseEffectId: 1064,
            element: CombatSkillElement.Fire);
        var fixture = Fixture(
            skills,
            roleSkillId: 604,
            backlashElement: CombatSkillElement.Fire);

        var result = Evaluate(fixture);

        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 604
                && item.GateKind
                    == CompleteLoadoutHardGateKind.InnerPowerBacklash
                && item.Code == "INNER_POWER_BACKLASH_ON_USE"
                && item.Status
                    == CompleteLoadoutFeasibilityStatus.Unsatisfied);
        Assert.DoesNotContain(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 100
                && item.Code == "INNER_POWER_BACKLASH_ON_USE");
    }

    [Fact]
    public void Missing_active_role_remains_unknown()
    {
        var fixture = ActiveAgilityFixture(observation: null);

        var result = Evaluate(fixture);

        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 134
                && item.GateKind
                    == CompleteLoadoutHardGateKind.ExecutionRequirements
                && item.Status == CompleteLoadoutFeasibilityStatus.Unknown);
    }

    [Fact]
    public void Conflicting_active_role_remains_conflicting()
    {
        var fixture = ActiveAgilityFixture(
            new TacticalExecutionObservation(
                "CONFLICTING_ACTIVE_ROLE",
                confirmsNewerThanSave: true,
                activeAgilitySkillId: 134),
            equippedSkillIds: [100, 101, 103, 104]);

        var result = Evaluate(fixture);

        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 134
                && item.GateKind
                    == CompleteLoadoutHardGateKind.ExecutionRequirements
                && item.Status
                    == CompleteLoadoutFeasibilityStatus.Conflicting
                && item.Code == "EXECUTION_REQUIREMENTS_CONFLICTING");
    }

    [Fact]
    public void Confirmed_different_active_role_is_unsatisfied()
    {
        var skills = DefaultSkills().ToList();
        skills[2] = Skill(
            134,
            SkillCategory.Agility,
            PracticeDirection.Reverse,
            reverseEffectId: 973);
        skills.Add(Skill(
            150,
            SkillCategory.Agility,
            PracticeDirection.Reverse));
        var fixture = Fixture(
            skills,
            roleSkillId: 134,
            observation: new TacticalExecutionObservation(
                "OTHER_ACTIVE_ROLE",
                confirmsNewerThanSave: true,
                activeAgilitySkillId: 150),
            equippedSkillIds: skills.Select(item => item.SkillId),
            referenceSkillIds: [100, 101, 134, 103, 104]);

        var result = Evaluate(fixture);

        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == 134
                && item.GateKind
                    == CompleteLoadoutHardGateKind.ExecutionRequirements
                && item.Status
                    == CompleteLoadoutFeasibilityStatus.Unsatisfied
                && item.Code == "EXECUTION_REQUIREMENTS_UNSATISFIED");
    }

    [Fact]
    public void Category_budget_uses_coupled_inner_power_and_universal_total()
    {
        var skills = DefaultSkills().ToArray();
        skills[0] = Skill(
            100,
            SkillCategory.Neigong,
            contribution: new SkillSlotContribution(2, 0, 0, 0, 1));
        var fixture = Fixture(
            skills,
            universal: new GenericSlotAllocation(0, 0, 0, 0, 0));

        var result = Evaluate(fixture);

        Assert.Contains(
            result.Feasibility.Facts,
            item => item.Code == "COUPLED_UNIVERSAL_TOTAL_MISMATCH"
                && item.Status
                    == CompleteLoadoutFeasibilityStatus.Unsatisfied
                && item.GateKind
                    == CompleteLoadoutHardGateKind.InnerPowerContribution);
        Assert.Null(result.DerivedBudgets);
    }

    [Theory]
    [InlineData(true, CompleteLoadoutFeasibilityStatus.Unsatisfied)]
    [InlineData(false, CompleteLoadoutFeasibilityStatus.Unknown)]
    public void Confirmed_missing_weapon_differs_from_unavailable_evidence(
        bool observeConfirmedAbsence,
        CompleteLoadoutFeasibilityStatus expected)
    {
        var observation = CurrentObservation(
            weapons: observeConfirmedAbsence ? [] : null,
            resources: SufficientResources(),
            manualConditions: ["USABLE_BLADE_TRICKS"]);
        var fixture = CurrentActiveAttackFixture(
            observation,
            observeConfirmedAbsence ? [] : [UnknownEquipment()]);

        AssertExecutionRequirementStatus(fixture, expected);
    }

    [Theory]
    [InlineData(true, CompleteLoadoutFeasibilityStatus.Unsatisfied)]
    [InlineData(false, CompleteLoadoutFeasibilityStatus.Unknown)]
    public void Confirmed_missing_resource_differs_from_unavailable_evidence(
        bool observeConfirmedAbsence,
        CompleteLoadoutFeasibilityStatus expected)
    {
        var fixture = CurrentActiveAttackFixture(CurrentObservation(
            weapons: [9],
            resources: observeConfirmedAbsence ? [] : null,
            manualConditions: ["USABLE_BLADE_TRICKS"]));

        AssertExecutionRequirementStatus(fixture, expected);
    }

    [Theory]
    [InlineData(true, CompleteLoadoutFeasibilityStatus.Unsatisfied)]
    [InlineData(false, CompleteLoadoutFeasibilityStatus.Unknown)]
    public void Confirmed_missing_trick_differs_from_unavailable_evidence(
        bool observeConfirmedAbsence,
        CompleteLoadoutFeasibilityStatus expected)
    {
        var fixture = CurrentActiveAttackFixture(CurrentObservation(
            weapons: [9],
            resources: SufficientResources(),
            manualConditions: observeConfirmedAbsence ? [] : null));

        AssertExecutionRequirementStatus(fixture, expected);
    }

    [Theory]
    [InlineData(4, CompleteLoadoutFeasibilityStatus.Unsatisfied)]
    [InlineData(null, CompleteLoadoutFeasibilityStatus.Unknown)]
    public void Confirmed_bad_distance_differs_from_unavailable_evidence(
        int? distance,
        CompleteLoadoutFeasibilityStatus expected)
    {
        var skills = DefaultSkills().ToArray();
        skills[2] = Skill(
            147,
            SkillCategory.Agility,
            PracticeDirection.Direct,
            directEffectId: 260);
        var fixture = Fixture(
            skills,
            roleSkillId: 147,
            observation: new TacticalExecutionObservation(
                "CURRENT_DISTANCE_EVIDENCE",
                confirmsNewerThanSave: true,
                distance: distance,
                activeAgilitySkillId: 147),
            ruleSet: VerifiedTacticalCombatRuleSets.CurrentLaterMagicSound);

        AssertExecutionRequirementStatus(fixture, expected, 147);
    }

    [Fact]
    public void Mutually_exclusive_active_agility_roles_are_not_combined()
    {
        var skills = DefaultSkills().ToList();
        skills[2] = Skill(
            134,
            SkillCategory.Agility,
            PracticeDirection.Reverse,
            reverseEffectId: 973);
        skills.Add(Skill(
            150,
            SkillCategory.Agility,
            PracticeDirection.Reverse,
            reverseEffectId: 989));
        var ids = skills.Select(item => item.SkillId).ToArray();
        var fixture = Fixture(
            skills,
            observation: new TacticalExecutionObservation(
                "ONE_ACTIVE_AGILITY",
                confirmsNewerThanSave: true,
                activeAgilitySkillId: 134),
            referenceSkillIds: ids,
            ruleSet: VerifiedTacticalCombatRuleSets.CurrentLaterMagicSound,
            roleSkillIds: [134, 150]);

        var result = Evaluate(fixture);

        var conflict = Assert.Single(
            result.Feasibility.Facts,
            item => item.Code == "ACTIVE_AGILITY_ROLE_CONFLICT");
        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Unsatisfied,
            conflict.Status);
        Assert.Equal([134, 150], conflict.AffectedReferenceSkillIds);
    }

    private static void AssertExecutionRequirementStatus(
        FixtureData fixture,
        CompleteLoadoutFeasibilityStatus expected,
        int skillId = 624)
    {
        var result = Evaluate(fixture);
        Assert.Contains(
            result.Feasibility.Facts,
            item => item.ReferenceSkillId == skillId
                && item.GateKind
                    == CompleteLoadoutHardGateKind.ExecutionRequirements
                && item.Status == expected);
    }

    private static FixtureData CurrentActiveAttackFixture(
        TacticalExecutionObservation observation,
        IEnumerable<EquipmentSnapshot>? equipment = null)
    {
        var skills = DefaultSkills().ToArray();
        skills[1] = Skill(
            624,
            SkillCategory.Attack,
            PracticeDirection.Reverse,
            gridCost: 3,
            mastered: true,
            reverseEffectId: 1234);
        return Fixture(
            skills,
            roleSkillId: 624,
            observation: observation,
            ruleSet: VerifiedTacticalCombatRuleSets.CurrentLaterMagicSound,
            equipment: equipment);
    }

    private static TacticalExecutionObservation CurrentObservation(
        IEnumerable<int>? weapons,
        IEnumerable<CombatResourceAmount>? resources,
        IEnumerable<string>? manualConditions) => new(
        "CURRENT_REQUIREMENT_EVIDENCE",
        confirmsNewerThanSave: true,
        equippedWeaponTypeIds: weapons,
        resources: resources,
        confirmedManualConditionCodes: manualConditions);

    private static CombatResourceAmount[] SufficientResources() =>
    [
        new CombatResourceAmount(
            CombatResourceKind.Stance,
            SnapshotValue<int>.Available(100)),
        new CombatResourceAmount(
            CombatResourceKind.Breath,
            SnapshotValue<int>.Available(100))
    ];

    private static EquipmentSnapshot UnknownEquipment() => new(
        0,
        SnapshotValue<long>.Unavailable("Unknown."),
        SnapshotValue<int>.Unavailable("Unknown."),
        SnapshotValue<string>.Unavailable("Unknown."),
        SnapshotValue<EquipmentKind>.Unavailable("Unknown."));

    private static FixtureData ActiveAgilityFixture(
        TacticalExecutionObservation? observation,
        IEnumerable<int>? equippedSkillIds = null)
    {
        var skills = DefaultSkills().ToArray();
        skills[2] = Skill(
            134,
            SkillCategory.Agility,
            PracticeDirection.Reverse,
            reverseEffectId: 973);
        return Fixture(
            skills,
            roleSkillId: 134,
            observation: observation,
            equippedSkillIds: equippedSkillIds);
    }

    private static CompleteLoadoutExactReferenceEvaluation Evaluate(
        FixtureData fixture) =>
        CompleteLoadoutExactReferenceEvaluator.Evaluate(
            fixture.Reference,
            fixture.Player,
            fixture.Context,
            fixture.Resolution,
            TestContext.Current.CancellationToken);

    private static FixtureData Fixture(
        IEnumerable<CombatSkillSnapshot>? skills = null,
        CompleteLoadoutPreparationHorizon horizon =
            CompleteLoadoutPreparationHorizon.VerifiedManualPreparation,
        IReadOnlyDictionary<int, CompleteLoadoutDirectionRequirement>?
            directionOverrides = null,
        int? roleSkillId = null,
        CombatSkillElement? backlashElement = null,
        string? gameDataVersion = null,
        TacticalExecutionObservation? observation = null,
        IEnumerable<int>? equippedSkillIds = null,
        IEnumerable<int>? referenceSkillIds = null,
        GenericSlotAllocation? universal = null,
        TacticalCombatRuleSet? ruleSet = null,
        IEnumerable<EquipmentSnapshot>? equipment = null,
        IEnumerable<int>? roleSkillIds = null)
    {
        var selectedRules = ruleSet ?? Rules;
        var learned = (skills ?? DefaultSkills()).ToArray();
        var referenceIds = (referenceSkillIds
            ?? learned.Take(5).Select(item => item.SkillId)).ToHashSet();
        var referenceSkills = learned.Where(item =>
            referenceIds.Contains(item.SkillId)).ToArray();
        var equipped = (equippedSkillIds
            ?? learned.Select(item => item.SkillId)).ToHashSet();
        var allocation = universal ?? new GenericSlotAllocation(0, 0, 0, 0, 0);
        var loadout = Loadout(learned.Where(item =>
            equipped.Contains(item.SkillId)));
        var capacities = Enum.GetValues<SkillCategory>().ToDictionary(
            category => category,
            category => Math.Max(
                category == SkillCategory.Neigong ? 6 : 2,
                learned.Where(item => equipped.Contains(item.SkillId)
                        && item.Category == category)
                    .Sum(Cost)));
        var playerBudgets = Budgets(
            learned.Where(item => equipped.Contains(item.SkillId)),
            capacities);
        var player = new PlayerCombatSnapshot(
            1,
            SnapshotValue<string>.Available("player"),
            learned,
            loadout,
            equipment: equipment ?? [],
            playerBudgets,
            allocation,
            legendaryBookCostSlots: [],
            legendaryBookCostAssignments: [],
            SnapshotValue<InnerPowerStateSnapshot>.Available(
                new InnerPowerStateSnapshot(
                    100,
                    SnapshotValue<string>.Available("inner power"),
                    SnapshotValue<string>.Available("effect"),
                    ElementAdjustmentSet.None,
                    ElementAdjustmentSet.None,
                    backlashElement)));
        var version = gameDataVersion
            ?? selectedRules.SupportedGameDataVersions[0];
        var snapshot = new CombatSnapshot(
            new CombatSnapshotMetadata(
                new string('A', 64),
                DateTimeOffset.Parse("2026-08-22T10:00:00Z"),
                SnapshotValue<DateTimeOffset>.Available(
                    DateTimeOffset.Parse("2026-08-22T09:00:00Z")),
                SnapshotValue<string>.Available(version)),
            player,
            new TargetCombatSnapshot(
                2,
                SnapshotValue<string>.Unavailable("Not required."),
                SnapshotValue<int>.Unavailable("Not required."),
                features: [],
                learnedSkills: [],
                SnapshotValue<CombatLoadoutSnapshot>.Unavailable(
                    "Not required."),
                equipment: []),
            warnings: []);
        var resolution = selectedRules.Resolve(
            version,
            selectedRules.SupportedTargetGoalCodes,
            selectedRules.SupportedGameDataVersions.Contains(
                version,
                StringComparer.Ordinal)
                ? ConfirmedEvidence(selectedRules, version)
                : []);
        var context = observation is null
            ? TacticalExecutionContextProjector.ProjectCurrentLoadout(
                snapshot,
                resolution,
                TestContext.Current.CancellationToken)
            : TacticalExecutionContextProjector.ProjectCurrentLoadout(
                snapshot,
                resolution,
                observation,
                TestContext.Current.CancellationToken);
        var reference = Reference(
            referenceSkills,
            capacities,
            allocation,
            version,
            horizon,
            directionOverrides,
            roleSkillIds ?? (roleSkillId.HasValue ? [roleSkillId.Value] : []),
            resolution);
        return new FixtureData(player, resolution, context, reference);
    }

    private static CompleteLoadoutReference Reference(
        IEnumerable<CombatSkillSnapshot> skills,
        IReadOnlyDictionary<SkillCategory, int> capacities,
        GenericSlotAllocation universal,
        string sourceVersion,
        CompleteLoadoutPreparationHorizon horizon,
        IReadOnlyDictionary<int, CompleteLoadoutDirectionRequirement>?
            directionOverrides,
        IEnumerable<int> roleSkillIds,
        TacticalCombatRuleResolution resolution)
    {
        var values = skills.ToArray();
        var tacticalIds = roleSkillIds.ToHashSet();
        var roles = resolution.IsResolved
            ? resolution.Roles
                .Where(item => tacticalIds.Contains(item.Rule.SkillId))
                .ToDictionary(item => item.Rule.SkillId, item =>
                    item.Rule.Identity)
            : [];
        var categories = Enum.GetValues<SkillCategory>().Select(category =>
        {
            var categorySkills = values.Where(item =>
                item.Category == category).ToArray();
            var items = categorySkills.Select(skill =>
                new CompleteLoadoutReferenceItem(
                    skill.SkillId,
                    skill.Category,
                    directionOverrides is not null
                        && directionOverrides.TryGetValue(
                            skill.SkillId,
                            out var direction)
                            ? direction
                            : CompleteLoadoutDirectionRequirement.Exact(
                                skill.Direction.IsAvailable
                                    ? skill.Direction.Value
                                    : PracticeDirection.Direct),
                    CompleteLoadoutEffectiveCostExpectation.Known(
                        Cost(skill)),
                    [roles.TryGetValue(skill.SkillId, out var role)
                        ? CompleteLoadoutRoleIntent.Tactical(
                            "VERIFIED_TACTICAL_ROLE",
                            role)
                        : CompleteLoadoutRoleIntent.ReferenceParityOnly(
                            "REFERENCE_PARITY")]))
                .ToArray();
            return new CompleteLoadoutCategoryObjective(
                category,
                CompleteLoadoutCategoryRequirement.Required,
                items,
                CompleteLoadoutBudgetTarget.Known(
                    categorySkills.Sum(Cost),
                    capacities[category]));
        });
        return new CompleteLoadoutReference(
            new CompleteLoadoutReferenceSource(
                CompleteLoadoutReferenceSourceKind.SanitizedScenarioFixture,
                "E9-EXACT-FEASIBILITY-TEST",
                sourceVersion),
            horizon,
            categories,
            CompleteLoadoutUniversalTarget.Known(universal));
    }

    private static IEnumerable<CombatSkillSnapshot> DefaultSkills() =>
    [
        Skill(100, SkillCategory.Neigong),
        Skill(101, SkillCategory.Attack),
        Skill(102, SkillCategory.Agility),
        Skill(103, SkillCategory.Defense),
        Skill(104, SkillCategory.Assistance)
    ];

    private static CombatSkillSnapshot Skill(
        int skillId,
        SkillCategory category,
        PracticeDirection? direction = PracticeDirection.Direct,
        int gridCost = 1,
        bool mastered = false,
        int directEffectId = 1,
        int reverseEffectId = 2,
        CombatSkillElement element = CombatSkillElement.Water,
        BreakthroughDirectionAvailability? breakthrough = null,
        SkillSlotContribution? contribution = null) => new(
        skillId,
        SnapshotValue<string>.Available($"skill {skillId}"),
        category,
        SnapshotValue<int>.Available(gridCost),
        SnapshotValue<bool>.Available(mastered),
        direction.HasValue
            ? SnapshotValue<PracticeDirection>.Available(direction.Value)
            : SnapshotValue<PracticeDirection>.Unavailable(
                "Breakthrough is not completed."),
        contribution ?? SkillSlotContribution.None,
        SnapshotValue<int>.Available(directEffectId),
        SnapshotValue<int>.Available(reverseEffectId),
        breakthrough is null
            ? null
            : SnapshotValue<BreakthroughDirectionAvailability>.Available(
                breakthrough),
        SnapshotValue<CombatSkillElement>.Available(element));

    private static CombatLoadoutSnapshot Loadout(
        IEnumerable<CombatSkillSnapshot> skills)
    {
        var values = skills.ToArray();
        return new CombatLoadoutSnapshot(
            values.Where(item => item.Category == SkillCategory.Neigong)
                .Select(item => item.SkillId),
            values.Where(item => item.Category == SkillCategory.Attack)
                .Select(item => item.SkillId),
            values.Where(item => item.Category == SkillCategory.Agility)
                .Select(item => item.SkillId),
            values.Where(item => item.Category == SkillCategory.Defense)
                .Select(item => item.SkillId),
            values.Where(item => item.Category == SkillCategory.Assistance)
                .Select(item => item.SkillId));
    }

    private static SlotBudgetSet Budgets(
        IEnumerable<CombatSkillSnapshot> skills,
        IReadOnlyDictionary<SkillCategory, int> capacities)
    {
        var values = skills.ToArray();
        return new SlotBudgetSet(Enum.GetValues<SkillCategory>().Select(
            category => new SlotBudget(
                category,
                values.Where(item => item.Category == category).Sum(Cost),
                capacities[category])));
    }

    private static int Cost(CombatSkillSnapshot skill) => Math.Max(
        CombatSkillCostCalculator.MinimumEffectiveCost,
        skill.GridCost.Value - (skill.Mastered.Value ? 1 : 0));

    private static TacticalRuleEvidenceObservation[] ConfirmedEvidence(
        TacticalCombatRuleSet rules,
        string gameDataVersion) =>
        rules.Transitions
            .SelectMany(item => item.EvidenceRequirements)
            .Concat(rules.Roles.SelectMany(item => item.EvidenceRequirements))
            .DistinctBy(item => (item.Identity.Code, item.Scope, item.Source))
            .Select((item, index) => new TacticalRuleEvidenceObservation(
                item.Identity,
                item.Scope,
                item.Source,
                TacticalRuleEvidenceDisposition.Confirmed,
                new TacticalEvidenceReference(
                    item.Source,
                    $"CONFIRMED_{index:000}",
                    gameDataVersion,
                    VerifiedTacticalCombatRuleSets.RuleVersion,
                    item.Scope == TacticalRuleEvidenceScope.ExactTarget
                        ? "EXACT_TARGET"
                        : "BROAD_RULE")))
            .ToArray();

    private sealed record FixtureData(
        PlayerCombatSnapshot Player,
        TacticalCombatRuleResolution Resolution,
        TacticalExecutionContext Context,
        CompleteLoadoutReference Reference);
}
