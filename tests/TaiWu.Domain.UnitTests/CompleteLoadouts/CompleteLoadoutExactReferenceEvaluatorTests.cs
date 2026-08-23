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
    public void Mutually_exclusive_active_agility_roles_form_one_rotation()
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

        var compatibility = Assert.Single(
            result.Feasibility.Facts,
            item => item.Code == "ACTIVE_AGILITY_ROLE_COMPATIBLE");
        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            compatibility.Status);
        Assert.Equal([134, 150], compatibility.AffectedReferenceSkillIds);

        var search = Search(fixture);
        var exact = Assert.Single(
            search.Candidates,
            candidate => candidate.Phase
                == CompleteLoadoutSearchPhase.ExactReference);
        Assert.Equal(134, exact.Loadout.ActiveAgility.SkillId);
        Assert.Equal(
            2,
            exact.Loadout.Skills.Count(skill =>
                skill.RoleAssignments.Any(assignment => assignment.UseKind
                    == TacticalRoleUseKind.ActiveAgility)));
    }

    [Fact]
    public void Complete_search_evaluates_exact_reference_before_general_bounds()
    {
        var fixture = Fixture();

        var result = Search(
            fixture,
            new CompleteLoadoutSearchBounds(
                maximumOptions: 1,
                maximumExploredCombinations: 1,
                maximumResults: 10));

        Assert.NotNull(result.ExactEvaluation);
        Assert.NotNull(result.Discovery);
        var exact = Assert.Single(result.Candidates);
        Assert.Equal(CompleteLoadoutSearchPhase.ExactReference, exact.Phase);
        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.OptionLimit,
            result.Coverage.Terminations);
        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.CombinationLimit,
            result.Coverage.Terminations);
        Assert.False(result.SearchCompleteness.IsExhaustive);
    }

    [Fact]
    public void Single_reference_failure_is_repaired_before_general_search()
    {
        var fixture = Fixture(
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });

        var result = Search(fixture);

        Assert.NotEqual(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            result.ExactEvaluation!.Feasibility.OverallStatus);
        Assert.Contains(result.Candidates, candidate =>
            candidate.Phase
                == CompleteLoadoutSearchPhase.DeterministicVariant
            && candidate.Loadout.Skills.Any(skill =>
                skill.SkillId == 101
                && skill.Direction == PracticeDirection.Direct));
        Assert.True(result.Coverage.EvaluatedDeterministicVariantCount > 0);
    }

    [Fact]
    public void Multiple_reference_failures_are_repaired_by_general_search()
    {
        var fixture = Fixture(
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse),
                [102] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });

        var result = Search(fixture);

        Assert.DoesNotContain(result.Candidates, candidate =>
            candidate.Phase
                == CompleteLoadoutSearchPhase.DeterministicVariant);
        Assert.Contains(result.Candidates, candidate =>
            candidate.Phase == CompleteLoadoutSearchPhase.GeneralSearch
            && candidate.Loadout.Skills.Count(skill =>
                skill.Direction == PracticeDirection.Direct) == 5);
    }

    [Fact]
    public void Contribution_equivalent_inner_power_recomputes_same_candidate()
    {
        var contribution = new SkillSlotContribution(2, 1, 0, 0, 1);
        var skills = DefaultSkills().Append(
            Skill(
                105,
                SkillCategory.Neigong,
                contribution: contribution)).ToArray();
        skills[0] = Skill(
            100,
            SkillCategory.Neigong,
            contribution: contribution);
        var fixture = Fixture(
            skills,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [100] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            },
            equippedSkillIds: [100, 101, 102, 103, 104],
            universal: new GenericSlotAllocation(1, 0, 0, 0, 0));

        var result = Search(fixture);

        var admission = Assert.Single(
            result.CandidateAdmissions,
            item => item.SkillId == 105);
        Assert.Contains(
            CompleteLoadoutCandidateAdmissionKind
                .ContributionEquivalentInnerPower,
            admission.Kinds);
        var replacement = Assert.Single(result.Candidates, candidate =>
            candidate.Loadout.Skills.Any(skill => skill.SkillId == 105));
        Assert.DoesNotContain(
            replacement.Loadout.Skills,
            skill => skill.SkillId == 100);
        Assert.Equal(
            replacement.Loadout.Skills
                .Where(skill => skill.Category == SkillCategory.Attack)
                .Sum(skill => skill.EffectiveCost),
            replacement.Loadout.DerivedBudgets[SkillCategory.Attack]
                .Used.Value);
        Assert.Equal(1, replacement.Loadout.UniversalAllocation.TotalSlots);
    }

    [Fact]
    public void Tactical_replacement_requires_same_version_matched_purpose()
    {
        var skills = DefaultSkills().ToList();
        skills[1] = Skill(
            686,
            SkillCategory.Attack,
            PracticeDirection.Reverse,
            reverseEffectId: 1422);
        skills.Add(Skill(
            602,
            SkillCategory.Attack,
            PracticeDirection.Reverse,
            reverseEffectId: 1062));
        var fixture = Fixture(
            skills,
            observation: CurrentObservation(
                weapons: [9],
                resources: SufficientResources(),
                manualConditions: ["USABLE_BLADE_TRICKS"]),
            ruleSet: VerifiedTacticalCombatRuleSets.CurrentLaterMagicSound,
            roleSkillId: 686);

        var result = Search(fixture);

        var admission = Assert.Single(
            result.CandidateAdmissions,
            item => item.SkillId == 602
                && item.Direction == PracticeDirection.Reverse);
        Assert.Contains(
            CompleteLoadoutCandidateAdmissionKind.TacticalRoleSubstitution,
            admission.Kinds);
        Assert.Contains(result.Candidates, candidate =>
            candidate.Phase
                == CompleteLoadoutSearchPhase.DeterministicVariant
            && candidate.Loadout.Skills.Any(skill => skill.SkillId == 602)
            && candidate.Loadout.Skills.All(skill => skill.SkillId != 686));
        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            result,
            fixture.Player);
        Assert.Contains(
            selection.Result.Deviations,
            deviation => deviation.Kind
                    == CompleteLoadoutDeviationKind.Replacement
                && deviation.ReasonCode
                    == "TACTICAL_ROLE_PURPOSE_REPLACEMENT");
    }

    [Fact]
    public void General_pruning_records_dominated_retained_identity()
    {
        var skills = DefaultSkills()
            .Append(Skill(105, SkillCategory.Assistance))
            .Append(Skill(106, SkillCategory.Assistance));
        var fixture = Fixture(skills);

        var result = Search(fixture);

        var pruning = Assert.Single(
            result.Pruning,
            item => item.SkillId == 106);
        Assert.Equal(
            CompleteLoadoutPruningRuleKind.DominatedRoleAndContribution,
            pruning.Rule);
        Assert.Equal(105, pruning.DominatorSkillId);
        var count = Assert.Single(result.PruningCounts);
        Assert.Equal(pruning.Rule, count.Rule);
        Assert.Equal(1, count.Count);
        Assert.DoesNotContain(
            result.Candidates,
            candidate => candidate.Phase
                    == CompleteLoadoutSearchPhase.GeneralSearch
                && candidate.Loadout.Skills.Any(skill =>
                    skill.SkillId == 106));
    }

    [Fact]
    public void Complete_search_returns_variant_limit_and_stable_order()
    {
        var fixture = Fixture(
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse),
                [102] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });
        var bounds = new CompleteLoadoutSearchBounds(
            maximumDeterministicVariants: 1);

        var first = Search(fixture, bounds);
        var second = Search(fixture, bounds);

        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.DeterministicVariantLimit,
            first.Coverage.Terminations);
        Assert.Equal(1, first.Coverage.GeneratedDeterministicVariantCount);
        Assert.Equal(
            first.Candidates.Select(candidate => candidate.Fingerprint),
            second.Candidates.Select(candidate => candidate.Fingerprint));
        Assert.Equal(first.Fingerprint, second.Fingerprint);
    }

    [Fact]
    public void Active_agility_choice_remains_coupled_to_selected_role()
    {
        var fixture = ActiveAgilityFixture(
            new TacticalExecutionObservation(
                "ACTIVE_AGILITY_SELECTION",
                confirmsNewerThanSave: true,
                activeAgilitySkillId: 134));

        var result = Search(fixture);

        var exact = Assert.Single(
            result.Candidates,
            candidate => candidate.Phase
                == CompleteLoadoutSearchPhase.ExactReference);
        Assert.Equal(
            CompleteLoadoutActiveRoleChoiceState.Selected,
            exact.Loadout.ActiveAgility.State);
        Assert.Equal(134, exact.Loadout.ActiveAgility.SkillId);
        Assert.Contains(
            exact.Loadout.Skills.Single(skill => skill.SkillId == 134)
                .RoleAssignments,
            assignment => assignment.UseKind
                == TacticalRoleUseKind.ActiveAgility);
    }

    [Fact]
    public void Complete_search_returns_reference_and_cancellation_bounds()
    {
        var fixture = Fixture();
        var referenceBound = Search(
            fixture,
            new CompleteLoadoutSearchBounds(maximumReferenceItems: 4));
        var cancelled = SearchCancelled(fixture);

        Assert.Null(referenceBound.ExactEvaluation);
        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.ReferenceItemLimit,
            referenceBound.Coverage.Terminations);
        Assert.Equal(
            CompleteLoadoutSearchCompletenessState.Cancelled,
            cancelled.SearchCompleteness.State);
        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.Cancelled,
            cancelled.Coverage.Terminations);
    }

    [Fact]
    public void Complete_search_returns_elapsed_and_result_bounds()
    {
        var fixture = Fixture();
        var elapsed = Search(
            fixture,
            new CompleteLoadoutSearchBounds(
                maximumElapsed: TimeSpan.FromMilliseconds(1)),
            new AdvancingTimeProvider(TimeSpan.FromSeconds(1)));
        var result = Search(
            fixture,
            new CompleteLoadoutSearchBounds(maximumResults: 1));

        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.ElapsedLimit,
            elapsed.Coverage.Terminations);
        Assert.Null(elapsed.ExactEvaluation);
        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.ResultLimit,
            result.Coverage.Terminations);
        Assert.Single(result.Candidates);
    }

    [Fact]
    public void Complete_search_returns_cancellation_during_general_search()
    {
        var fixture = Fixture();
        using var source = new CancellationTokenSource();
        var result = SearchCancellingDuringGeneral(fixture, source);

        Assert.NotNull(result.ExactEvaluation);
        Assert.NotNull(result.Discovery);
        Assert.Equal(
            CompleteLoadoutSearchCompletenessState.Cancelled,
            result.SearchCompleteness.State);
        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.Cancelled,
            result.Coverage.Terminations);
        Assert.True(result.Coverage.ExploredCombinationCount > 0);
    }

    [Fact]
    public void Selector_returns_exact_reference_with_one_mapping_per_item()
    {
        var fixture = Fixture();
        var search = Search(fixture);

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            search,
            fixture.Player);

        Assert.Equal(
            CompleteLoadoutSelectionMode.ExactReference,
            selection.Result.SelectionMode);
        Assert.Equal(
            fixture.Reference.Items.Length,
            selection.Result.Deviations.Length);
        Assert.All(selection.Result.Deviations, deviation =>
            Assert.Equal(
                CompleteLoadoutDeviationKind.ExactMatch,
                deviation.Kind));
        Assert.Equal(
            selection.SelectedCandidateFingerprint,
            selection.CandidateRanks[0].CandidateFingerprint);
        Assert.False(selection.IsClosestFoundWithinBounds);
    }

    [Fact]
    public void Exact_selection_can_require_verified_manual_preparation()
    {
        var skills = DefaultSkills().ToArray();
        skills[1] = Skill(
            101,
            SkillCategory.Attack,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                false,
                true,
                [PracticeDirection.Reverse]));
        var fixture = Fixture(
            skills,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            Search(fixture),
            fixture.Player);

        Assert.Equal(
            CompleteLoadoutSelectionMode.ExactReference,
            selection.Result.SelectionMode);
        Assert.Equal(
            CompleteLoadoutExecutionReadinessState
                .FeasibleAfterManualPreparation,
            selection.Result.ExecutionReadiness.State);
    }

    [Fact]
    public void Selector_prefers_identity_direction_change_over_replacement()
    {
        var skills = DefaultSkills().Append(
            Skill(105, SkillCategory.Attack));
        var fixture = Fixture(
            skills,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            Search(fixture),
            fixture.Player);

        Assert.Equal(
            CompleteLoadoutSelectionMode.ClosestFeasible,
            selection.Result.SelectionMode);
        Assert.Contains(
            selection.Result.SelectedLoadout!.Skills,
            skill => skill.SkillId == 101
                && skill.Direction == PracticeDirection.Direct);
        Assert.Contains(
            selection.Result.Deviations,
            deviation => deviation.Kind
                == CompleteLoadoutDeviationKind.DirectionChange
                && deviation.ReferenceItem?.SkillId == 101);
        Assert.DoesNotContain(
            selection.Result.Deviations,
            deviation => deviation.Kind
                == CompleteLoadoutDeviationKind.Replacement
                && deviation.ReferenceItem?.SkillId == 101);
    }

    [Fact]
    public void Selector_uses_current_change_count_only_after_parity_ties()
    {
        var contribution = new SkillSlotContribution(1, 1, 1, 1, 0);
        var skills = DefaultSkills().ToArray();
        skills[0] = Skill(
            100,
            SkillCategory.Neigong,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                isBrokenOut: false,
                canBreakthroughNow: false,
                availableDirections: []),
            contribution: contribution);
        var learned = skills
            .Append(Skill(
                105,
                SkillCategory.Neigong,
                contribution: contribution))
            .Append(Skill(
                106,
                SkillCategory.Neigong,
                contribution: contribution))
            .ToArray();
        var fixture = Fixture(
            learned,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [100] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            },
            equippedSkillIds: [101, 102, 103, 104, 106]);

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            Search(fixture),
            fixture.Player);

        Assert.Contains(
            selection.Result.SelectedLoadout!.Skills,
            skill => skill.SkillId == 106);
        Assert.DoesNotContain(
            selection.Result.SelectedLoadout.Skills,
            skill => skill.SkillId is 100 or 105);
        Assert.Equal(0, selection.CandidateRanks[0].ManualChangeCount);
        Assert.All(selection.CandidateRanks, rank =>
            Assert.Equal(0, rank.VerifiedMarginalCapacityValue));
    }

    [Fact]
    public void Selector_explains_budget_and_universal_changes()
    {
        var fixture = Fixture(
            universal: new GenericSlotAllocation(1, 1, 0, 0, 0));
        var categories = fixture.Reference.Categories.Select(objective =>
            objective.Category == SkillCategory.Attack
                ? new CompleteLoadoutCategoryObjective(
                    objective.Category,
                    objective.Requirement,
                    objective.Items,
                    CompleteLoadoutBudgetTarget.Known(
                        objective.DisplayedBudget.Used!.Value,
                        objective.DisplayedBudget.Capacity!.Value + 1))
                : objective);
        var reference = new CompleteLoadoutReference(
            fixture.Reference.Source,
            fixture.Reference.PreparationHorizon,
            categories,
            CompleteLoadoutUniversalTarget.Known(
                new GenericSlotAllocation(1, 0, 0, 1, 0)));
        fixture = fixture with { Reference = reference };

        var selection = CompleteLoadoutSelector.Select(
            reference,
            Search(fixture),
            fixture.Player);

        Assert.Equal(
            CompleteLoadoutSelectionMode.ClosestFeasible,
            selection.Result.SelectionMode);
        Assert.Contains(
            selection.Result.Deviations,
            deviation => deviation.Kind
                    == CompleteLoadoutDeviationKind.CategoryCapacityChange
                && deviation.Category == SkillCategory.Attack);
        Assert.Contains(
            selection.Result.Deviations,
            deviation => deviation.Kind
                == CompleteLoadoutDeviationKind.UniversalAllocationChange);
    }

    [Fact]
    public void Selector_labels_bounded_closest_result()
    {
        var fixture = Fixture(
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });
        var search = Search(
            fixture,
            new CompleteLoadoutSearchBounds(
                maximumOptions: 1,
                maximumExploredCombinations: 1));

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            search,
            fixture.Player);

        Assert.Equal(
            CompleteLoadoutSelectionMode.ClosestFeasible,
            selection.Result.SelectionMode);
        Assert.True(selection.IsClosestFoundWithinBounds);
        Assert.False(selection.Result.SearchCompleteness.IsExhaustive);
    }

    [Fact]
    public void Selector_reports_earliest_invariant_when_none_is_feasible()
    {
        var skills = DefaultSkills().ToArray();
        skills[1] = Skill(
            101,
            SkillCategory.Attack,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                isBrokenOut: false,
                canBreakthroughNow: false,
                availableDirections: []));
        var fixture = Fixture(
            skills,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            });

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            Search(fixture),
            fixture.Player);

        Assert.Equal(
            CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
            selection.Result.SelectionMode);
        Assert.Null(selection.Result.SelectedLoadout);
        Assert.NotNull(selection.EarliestFailedInvariantCode);
        Assert.Single(selection.Result.Deviations);
        Assert.Null(selection.Result.Deviations[0].SelectedSkill);
    }

    [Fact]
    public void Selector_reports_search_limit_when_exact_never_started()
    {
        var fixture = Fixture();

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            SearchCancelled(fixture),
            fixture.Player);

        Assert.Equal(
            CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
            selection.Result.SelectionMode);
        Assert.Equal(
            "EXACT_REFERENCE_CANCELLED",
            selection.EarliestFailedInvariantCode);
        Assert.Equal(
            CompleteLoadoutSearchCompletenessState.Cancelled,
            selection.Result.SearchCompleteness.State);
    }

    [Fact]
    public void Selector_prefers_ready_now_before_late_manual_change_savings()
    {
        var contribution = new SkillSlotContribution(1, 0, 0, 0, 0);
        var skills = DefaultSkills().ToArray();
        skills[0] = Skill(
            100,
            SkillCategory.Neigong,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                false,
                false,
                []),
            contribution: contribution);
        var learned = skills
            .Append(Skill(
                105,
                SkillCategory.Neigong,
                contribution: contribution))
            .Append(Skill(
                106,
                SkillCategory.Neigong,
                direction: null,
                breakthrough: new BreakthroughDirectionAvailability(
                    false,
                    true,
                    [PracticeDirection.Direct]),
                contribution: contribution));
        var fixture = Fixture(
            learned,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [100] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            },
            equippedSkillIds: [101, 102, 103, 104, 106]);
        var search = Search(fixture);

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            search,
            fixture.Player);

        Assert.Contains(
            selection.Result.SelectedLoadout!.Skills,
            skill => skill.SkillId == 105);
        var ready = search.Candidates.Single(candidate =>
            candidate.Loadout.Skills.Any(skill => skill.SkillId == 105));
        var prepared = search.Candidates.Single(candidate =>
            candidate.Loadout.Skills.Any(skill => skill.SkillId == 106));
        Assert.Equal(
            0,
            selection.CandidateRanks.Single(rank =>
                rank.CandidateFingerprint == ready.Fingerprint)
                .ReadinessOrder);
        Assert.Equal(
            1,
            selection.CandidateRanks.Single(rank =>
                rank.CandidateFingerprint == prepared.Fingerprint)
                .ReadinessOrder);
    }

    [Fact]
    public void Selector_prefers_verified_tactical_value_before_manual_change()
    {
        var skills = DefaultSkills().ToArray();
        skills[1] = Skill(
            101,
            SkillCategory.Attack,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                false,
                false,
                []));
        var learned = skills
            .Append(Skill(105, SkillCategory.Attack))
            .Append(Skill(
                602,
                SkillCategory.Attack,
                PracticeDirection.Reverse,
                reverseEffectId: 1062));
        var fixture = Fixture(
            learned,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [101] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            },
            observation: CurrentObservation(
                weapons: [9],
                resources: SufficientResources(),
                manualConditions: ["USABLE_BLADE_TRICKS"]),
            equippedSkillIds: [100, 102, 103, 104, 105],
            ruleSet: VerifiedTacticalCombatRuleSets.CurrentLaterMagicSound);

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            Search(fixture),
            fixture.Player);

        Assert.Contains(
            selection.Result.SelectedLoadout!.Skills,
            skill => skill.SkillId == 602);
        Assert.DoesNotContain(
            selection.Result.SelectedLoadout.Skills,
            skill => skill.SkillId == 105);
        Assert.True(
            selection.CandidateRanks[0].VerifiedDistinctTacticalRoleCount > 0);
        Assert.True(selection.CandidateRanks[0].ManualChangeCount > 0);
        Assert.Contains(
            selection.Result.Deviations,
            deviation => deviation.Kind
                    == CompleteLoadoutDeviationKind.Replacement
                && deviation.ReasonCode == "CATEGORY_REPLACEMENT");
    }

    [Fact]
    public void Selector_uses_semantic_identity_as_final_tie_break()
    {
        var contribution = new SkillSlotContribution(1, 0, 0, 0, 0);
        var skills = DefaultSkills().ToArray();
        skills[0] = Skill(
            100,
            SkillCategory.Neigong,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                false,
                false,
                []),
            contribution: contribution);
        var learned = skills
            .Append(Skill(
                105,
                SkillCategory.Neigong,
                contribution: contribution))
            .Append(Skill(
                106,
                SkillCategory.Neigong,
                contribution: contribution));
        var fixture = Fixture(
            learned,
            directionOverrides: new Dictionary<int,
                CompleteLoadoutDirectionRequirement>
            {
                [100] = CompleteLoadoutDirectionRequirement.Exact(
                    PracticeDirection.Reverse)
            },
            equippedSkillIds: [101, 102, 103, 104]);
        var search = Search(fixture);

        var selection = CompleteLoadoutSelector.Select(
            fixture.Reference,
            search,
            fixture.Player);

        var tied = search.Candidates.Where(candidate =>
                candidate.Loadout.Skills.Any(skill =>
                    skill.SkillId is 105 or 106))
            .Select(candidate => candidate.Loadout.Fingerprint)
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(2, tied.Length);
        Assert.Equal(
            tied[0],
            selection.Result.SelectedLoadout!.Fingerprint);
    }

    [Fact]
    public void Selector_emits_omission_and_budget_deviation_for_missing_item()
    {
        var skills = DefaultSkills().Append(Skill(
            105,
            SkillCategory.Attack,
            direction: null,
            breakthrough: new BreakthroughDirectionAvailability(
                false,
                false,
                []))).ToArray();
        var fixture = Fixture(skills);
        var attack = fixture.Reference[SkillCategory.Attack];
        var missing = new CompleteLoadoutReferenceItem(
            105,
            SkillCategory.Attack,
            CompleteLoadoutDirectionRequirement.Exact(
                PracticeDirection.Reverse),
            CompleteLoadoutEffectiveCostExpectation.Known(1),
            [CompleteLoadoutRoleIntent.ReferenceParityOnly(
                "REFERENCE_PARITY")]);
        var categories = fixture.Reference.Categories.Select(objective =>
            objective.Category == SkillCategory.Attack
                ? new CompleteLoadoutCategoryObjective(
                    SkillCategory.Attack,
                    CompleteLoadoutCategoryRequirement.Required,
                    attack.Items.Append(missing),
                    CompleteLoadoutBudgetTarget.Known(2, 2))
                : objective);
        var reference = new CompleteLoadoutReference(
            fixture.Reference.Source,
            fixture.Reference.PreparationHorizon,
            categories,
            fixture.Reference.UniversalTarget);
        fixture = fixture with { Reference = reference };

        var selection = CompleteLoadoutSelector.Select(
            reference,
            Search(fixture),
            fixture.Player);

        Assert.Contains(
            selection.Result.Deviations,
            deviation => deviation.Kind
                    == CompleteLoadoutDeviationKind.Omission
                && deviation.ReferenceItem?.SkillId == 105);
        Assert.Contains(
            selection.Result.Deviations,
            deviation => deviation.Kind
                    == CompleteLoadoutDeviationKind.CategoryCapacityChange
                && deviation.Category == SkillCategory.Attack);
    }

    [Fact]
    public void Selector_explains_every_selected_extra_in_bounded_candidate()
    {
        var fixture = Fixture(DefaultSkills().Append(
            Skill(105, SkillCategory.Assistance)));
        var categories = fixture.Reference.Categories.Select(objective =>
            objective.Category == SkillCategory.Attack
                ? new CompleteLoadoutCategoryObjective(
                    objective.Category,
                    objective.Requirement,
                    objective.Items,
                    CompleteLoadoutBudgetTarget.Known(
                        objective.DisplayedBudget.Used!.Value,
                        objective.DisplayedBudget.Capacity!.Value + 1))
                : objective);
        var reference = new CompleteLoadoutReference(
            fixture.Reference.Source,
            fixture.Reference.PreparationHorizon,
            categories,
            fixture.Reference.UniversalTarget);
        fixture = fixture with { Reference = reference };
        var search = Search(
            fixture,
            new CompleteLoadoutSearchBounds(
                maximumExploredCombinations: 1));

        var selection = CompleteLoadoutSelector.Select(
            reference,
            search,
            fixture.Player);

        Assert.Contains(
            selection.Result.Deviations,
            deviation => deviation.Kind
                    == CompleteLoadoutDeviationKind.SelectedExtra
                && deviation.SelectedSkill?.SkillId == 105
                && deviation.ReasonCode == "SELECTED_RETAINED_EXTRA");
        Assert.True(selection.IsClosestFoundWithinBounds);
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

    private static CompleteLoadoutSearchResult Search(
        FixtureData fixture,
        CompleteLoadoutSearchBounds? bounds = null,
        TimeProvider? timeProvider = null)
    {
        return CompleteLoadoutSearch.Search(
            new CompleteLoadoutSearchRequest(
                fixture.Reference,
                fixture.Player,
                fixture.Context,
                fixture.Resolution,
                bounds: bounds),
            timeProvider,
            TestContext.Current.CancellationToken);
    }

    private static CompleteLoadoutSearchResult SearchCancelled(
        FixtureData fixture)
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
#pragma warning disable xUnit1051
        return CompleteLoadoutSearch.Search(
            new CompleteLoadoutSearchRequest(
                fixture.Reference,
                fixture.Player,
                fixture.Context,
                fixture.Resolution),
            cancellationToken: source.Token);
#pragma warning restore xUnit1051
    }

    private static CompleteLoadoutSearchResult SearchCancellingDuringGeneral(
        FixtureData fixture,
        CancellationTokenSource source)
    {
#pragma warning disable xUnit1051
        return CompleteLoadoutSearch.Search(
            new CompleteLoadoutSearchRequest(
                fixture.Reference,
                fixture.Player,
                fixture.Context,
                fixture.Resolution),
            new CancellingTimeProvider(source, cancelOnCall: 27),
            source.Token);
#pragma warning restore xUnit1051
    }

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

    private sealed class AdvancingTimeProvider(TimeSpan step) : TimeProvider
    {
        private long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp()
        {
            var current = _timestamp;
            _timestamp += step.Ticks;
            return current;
        }
    }

    private sealed class CancellingTimeProvider(
        CancellationTokenSource source,
        int cancelOnCall) : TimeProvider
    {
        private int _calls;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp()
        {
            _calls++;
            if (_calls == cancelOnCall)
            {
                source.Cancel();
            }

            return 0;
        }
    }
}
