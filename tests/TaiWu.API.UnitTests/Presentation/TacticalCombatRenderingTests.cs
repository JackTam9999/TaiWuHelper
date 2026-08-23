using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NSubstitute;
using TaiWu.Application.Localization;
using TaiWu.Application.TacticalCombat;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.CombatRecommendations;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;
using TaiWuAPI.Components.Recommendations;
using TaiWuAPI.Contracts.CombatRecommendations;
using TaiWuAPI.Localization;
using TaiWuAPI.Presentation;
using Xunit;
using TacticalCombatPlanComponent =
    TaiWuAPI.Components.Recommendations.TacticalCombatPlan;

namespace TaiWu.API.UnitTests.Presentation;

public sealed partial class TacticalCombatRenderingTests
{
    [Fact]
    public async Task Complete_plan_has_one_semantic_stage_list_and_manual_boundary()
    {
        var html = await RenderAsync(Model());
        var text = VisibleText(html);

        Assert.Contains("Tactical plan", text);
        Assert.Contains("霍劍嬋", text);
        Assert.Contains("Balanced", text);
        Assert.Contains("Fallback only", text);
        Assert.Contains("Preparation", text);
        Assert.Contains("Opening", text);
        Assert.Contains("Target-state response", text);
        Assert.Contains("Recovery", text);
        Assert.Contains("Finish evidence unavailable", text);
        Assert.Contains("Fallback", text);
        Assert.Contains("When / condition", text);
        Assert.Contains("Do manually", text);
        Assert.Contains("Expected verified purpose", text);
        Assert.Contains("Review step evidence", text);
        Assert.Contains("No action was sent to the game", text);
        Assert.Single(Regex.Matches(html, "<ol").Cast<Match>());
        Assert.DoesNotContain("type=\"checkbox\"", html);
        Assert.DoesNotContain("win probability", text,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("predicted damage", text,
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<details", html);
        Assert.Contains("<summary", html);
    }

    [Fact]
    public async Task Chinese_plan_exposes_equivalent_status_steps_and_evidence()
    {
        var html = await RenderAsync(Model(), TaiwuLanguage.Chinese);
        var text = VisibleText(html);

        Assert.Contains("戰術計畫", text);
        Assert.Contains("精確目標", text);
        Assert.Contains("均衡", text);
        Assert.Contains("僅有後備方案", text);
        Assert.Contains("戰前準備", text);
        Assert.Contains("開場", text);
        Assert.Contains("目標狀態應對", text);
        Assert.Contains("恢復", text);
        Assert.Contains("缺少收尾證據", text);
        Assert.Contains("後備方案", text);
        Assert.Contains("需要確認", text);
        Assert.Contains("資料衝突", text);
        Assert.Contains("查看步驟證據", text);
        Assert.Contains("未向遊戲傳送任何操作", text);
    }

    [Fact]
    public async Task Exact_loadout_is_bilingual_and_keeps_identical_skill_facts()
    {
        var model = Model() with { SelectedLoadout = SelectedLoadout() };
        var english = VisibleText(await RenderAsync(model));
        var chinese = VisibleText(await RenderAsync(
            model,
            TaiwuLanguage.Chinese));

        Assert.Contains("Exact selected loadout", english);
        Assert.Contains("Main active attack", english);
        Assert.Contains("Switch-only backup", english);
        Assert.Contains("Recovery casts: 3", english);
        Assert.Contains("Manual loadout changes", english);
        Assert.Contains("精確所選運功", chinese);
        Assert.Contains("主力摧破", chinese);
        Assert.Contains("切換備用", chinese);
        Assert.Contains("恢復施放: 3", chinese);
        Assert.Contains("手動運功變更", chinese);
        foreach (var exact in new[]
                 {
                     "Reverse suppression",
                     "Recovery cast",
                     "Defense backup",
                     "2 / 10"
                 })
        {
            Assert.Contains(exact, english);
            Assert.Contains(exact, chinese);
        }
    }

    [Fact]
    public async Task Complete_exact_reference_is_the_single_primary_loadout_in_both_languages()
    {
        var model = Model() with
        {
            SelectedLoadout = SelectedLoadout(),
            CompleteLoadout = CompleteLoadout(
                CompleteLoadoutSelectionMode.ExactReference),
            HasLegacyDiagnostic = true
        };
        var english = VisibleText(await RenderAsync(model));
        var chinese = VisibleText(await RenderAsync(
            model,
            TaiwuLanguage.Chinese));

        Assert.Contains("Complete combat loadout", english);
        Assert.Contains("Exact reference", english);
        Assert.Contains("Selection mode Exact reference", english);
        Assert.Contains("Execution readiness Ready now", english);
        Assert.Contains("Requested 9 / 10", english);
        Assert.Contains("Current 8 / 10", english);
        Assert.Contains("Selected 9 / 10", english);
        Assert.Contains("Generated 8", english);
        Assert.Contains("Allocated 8", english);
        Assert.Contains("Unallocated 0", english);
        Assert.Contains("Verified active attack role", english);
        Assert.Contains("Exact match", english);
        Assert.Contains(
            "Tactical timing for the selected complete loadout",
            english);
        Assert.Contains(
            "These timing notes do not select a second loadout",
            english);
        Assert.DoesNotContain("Exact selected loadout", english);
        Assert.DoesNotContain("Reverse suppression", english);

        Assert.Contains("完整運功配置", chinese);
        Assert.Contains("完全符合參考配置", chinese);
        Assert.Contains("選擇模式", chinese);
        Assert.Contains("執行準備狀態", chinese);
        Assert.Contains("要求 9 / 10", chinese);
        Assert.Contains("目前 8 / 10", chinese);
        Assert.Contains("所選 9 / 10", chinese);
        Assert.Contains("產生 8", chinese);
        Assert.Contains("已分配 8", chinese);
        Assert.Contains("未分配 0", chinese);
        Assert.Contains("已驗證的主動摧破角色", chinese);
        Assert.Contains("完全符合", chinese);
    }

    [Fact]
    public async Task Complete_result_exposes_focus_live_copy_print_and_native_disclosures()
    {
        var html = await RenderAsync(Model() with
        {
            CompleteLoadout = CompleteLoadout(
                CompleteLoadoutSelectionMode.ClosestFeasible,
                withinBounds: true,
                CompleteLoadoutSearchCompletenessState.Bounded)
        });

        Assert.Single(Regex.Matches(
            html,
            "id=\"complete-loadout-heading\""));
        Assert.Contains(
            "id=\"complete-loadout-heading\" tabindex=\"-1\"",
            html);
        Assert.Contains("role=\"status\"", html);
        Assert.Contains("aria-live=\"polite\"", html);
        Assert.Contains("aria-atomic=\"true\"", html);
        Assert.Contains("Copy complete loadout", html);
        Assert.Contains("Print complete loadout", html);
        Assert.Contains("<details", html);
        Assert.Contains("<summary", html);
        Assert.DoesNotContain("<table", html);
    }

    [Theory]
    [InlineData(
        CompleteLoadoutSelectionMode.ClosestFeasible,
        false,
        CompleteLoadoutSearchCompletenessState.Exhaustive,
        "Closest feasible complete loadout")]
    [InlineData(
        CompleteLoadoutSelectionMode.ClosestFeasible,
        true,
        CompleteLoadoutSearchCompletenessState.Bounded,
        "Closest complete loadout found within bounds")]
    [InlineData(
        CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
        false,
        CompleteLoadoutSearchCompletenessState.Exhaustive,
        "No feasible complete loadout")]
    public async Task Complete_selection_outcomes_have_distinct_text(
        CompleteLoadoutSelectionMode mode,
        bool withinBounds,
        CompleteLoadoutSearchCompletenessState searchState,
        string expected)
    {
        var complete = CompleteLoadout(mode, withinBounds, searchState);
        if (mode == CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout)
        {
            complete = complete with
            {
                ExecutionReadiness =
                    CompleteLoadoutExecutionReadinessState.NotFeasible
            };
        }

        var text = VisibleText(await RenderAsync(Model() with
        {
            Status = mode
                == CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout
                    ? TacticalCombatRecommendationStatus
                        .NoFeasibleCompleteLoadout
                    : TacticalCombatRecommendationStatus.Success,
            CompleteLoadout = complete
        }));

        Assert.Contains(expected, text);
        if (searchState == CompleteLoadoutSearchCompletenessState.Bounded)
        {
            Assert.Contains("Combination limit", text);
            Assert.Contains("Increase the affected bound", text);
        }
    }

    [Fact]
    public async Task Prepared_complete_result_lists_manual_boundary_before_roles()
    {
        var complete = CompleteLoadout(
            CompleteLoadoutSelectionMode.ExactReference) with
        {
            ExecutionReadiness = CompleteLoadoutExecutionReadinessState
                .FeasibleAfterManualPreparation,
            ManualPreparation =
            [
                new CompleteLoadoutManualStepViewModel(
                    604,
                    new BilingualText(
                        "Complete the verified Reverse breakthrough/pages for Skill 604.",
                        "完成 Skill 604 已驗證的逆練突破／書頁。"),
                    new BilingualText(
                        "Information only: change it manually and calculate again.",
                        "僅供參考：請手動變更並重新計算。"))
            ]
        };
        var text = VisibleText(await RenderAsync(Model() with
        {
            CompleteLoadout = complete
        }));

        Assert.Contains("Effects are not available yet", text);
        Assert.Contains("Information only", text);
        Assert.True(
            text.IndexOf("Manual preparation required", StringComparison.Ordinal)
            < text.IndexOf("Verified active attack role", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(TacticalPlanSurfaceState.Loading,
        "Calculating a complete replacement result")]
    [InlineData(TacticalPlanSurfaceState.PreviousResult, "Previous result")]
    [InlineData(TacticalPlanSurfaceState.Cancelled, "calculation was cancelled")]
    [InlineData(TacticalPlanSurfaceState.ObservationReplaced,
        "target observation replaced the prior result")]
    [InlineData(TacticalPlanSurfaceState.Failure, "could not be calculated")]
    public async Task Transitional_states_are_visible_and_never_mix_active_steps(
        TacticalPlanSurfaceState state,
        string expected)
    {
        var model = state == TacticalPlanSurfaceState.ObservationReplaced
            ? null
            : Model();
        var html = await RenderAsync(model, surfaceState: state);
        var text = VisibleText(html);

        Assert.Contains(expected, text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("role=\"status\"", html);
        Assert.Contains("No action was sent to the game", text);
        if (model is not null)
        {
            Assert.Contains("aria-disabled=\"true\"", html);
        }
    }

    [Theory]
    [InlineData(TacticalSearchTerminator.OptionLimit, 16, "Option limit")]
    [InlineData(TacticalSearchTerminator.ExplorationLimit, 80, "Exploration limit")]
    [InlineData(TacticalSearchTerminator.TimeLimit, 2000, "Time limit")]
    [InlineData(TacticalSearchTerminator.ResultLimit, 25, "Result limit")]
    [InlineData(TacticalSearchTerminator.Cancelled, 0, "Cancelled")]
    public async Task Every_search_bound_is_named_without_optimality_claim(
        TacticalSearchTerminator terminator,
        int bound,
        string expected)
    {
        var model = Model() with
        {
            Status = TacticalCombatRecommendationStatus.SearchTruncated,
            Search = Search(isComplete: false, terminator, bound)
        };
        var text = VisibleText(await RenderAsync(model));

        Assert.Contains(
            "Highest-ranked result found within the stated bounds",
            text);
        Assert.Contains(expected, text);
        Assert.DoesNotContain("optimal", text,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Search complete", text);
    }

    [Fact]
    public async Task Partial_conflicting_and_unsupported_states_use_text_and_cues()
    {
        var model = Model() with
        {
            Status = TacticalCombatRecommendationStatus.PartialEvidence,
            FinishDisposition = TacticalFinishDisposition.Unsupported,
            CriticalGaps =
            [
                Gap(TacticalConditionPresentationState.NeedsConfirmation),
                Gap(TacticalConditionPresentationState.Conflicting),
                Gap(TacticalConditionPresentationState.Unsupported),
                Gap(TacticalConditionPresentationState.Unsatisfied)
            ]
        };
        var text = VisibleText(await RenderAsync(model));

        Assert.Contains("Partial evidence", text);
        Assert.Contains("Needs confirmation", text);
        Assert.Contains("Conflicting", text);
        Assert.Contains("Unsupported", text);
        Assert.Contains("Unsatisfied", text);
        Assert.Contains("Finish evidence unavailable", text);
    }

    [Theory]
    [InlineData(TacticalCombatRecommendationStatus.Success, "Plan available")]
    [InlineData(TacticalCombatRecommendationStatus.PartialEvidence,
        "Partial evidence")]
    [InlineData(TacticalCombatRecommendationStatus.UnsupportedChain,
        "Tactical rules unsupported")]
    [InlineData(TacticalCombatRecommendationStatus.NoCandidate,
        "No tactical candidate")]
    [InlineData(TacticalCombatRecommendationStatus.SearchTruncated,
        "Search bounded")]
    [InlineData(TacticalCombatRecommendationStatus.SourceFailure,
        "Tactical source unavailable")]
    [InlineData(TacticalCombatRecommendationStatus.ContextFailure,
        "Tactical calculation unavailable")]
    public async Task Result_status_matrix_has_distinct_visible_copy(
        TacticalCombatRecommendationStatus status,
        string expected)
    {
        var model = Model() with { Status = status };
        var text = VisibleText(await RenderAsync(model));

        Assert.Contains(expected, text);
    }

    [Fact]
    public async Task Candidate_details_are_grouped_bounded_and_use_names()
    {
        var candidates = Enumerable.Range(1, 30)
            .Select(index => new TacticalCandidateViewModel(
                $"Named option {index}",
                SkillCategory.Attack,
                PracticeDirection.Reverse,
                RequiresBreakthrough: false,
                new BilingualText(
                    "A hard feasibility requirement failed.",
                    "未通過硬性可行性需求。")))
            .ToArray();
        var model = Model() with
        {
            CandidateGroups =
            [
                new TacticalCandidateGroupViewModel(
                    TacticalCandidatePresentationGroup.Rejected,
                    candidates)
            ]
        };
        var html = await RenderAsync(model);
        var text = VisibleText(html);

        Assert.Contains("Showing 25 of 30", text);
        Assert.Contains("Named option 25", text);
        Assert.DoesNotContain("Named option 26", text);
        Assert.Contains("Show more", text);
        Assert.DoesNotContain("skill:", text,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Candidate_paging_is_scoped_to_one_semantic_result()
    {
        var group = new TacticalCandidateGroupViewModel(
            TacticalCandidatePresentationGroup.Rejected,
            Enumerable.Range(1, 30)
                .Select(index => new TacticalCandidateViewModel(
                    $"Named option {index}",
                    SkillCategory.Attack,
                    PracticeDirection.Reverse,
                    RequiresBreakthrough: false,
                    new BilingualText("Rejected.", "未採用。")))
                .ToArray());
        var first = Model();
        var replacement = first with
        {
            SemanticFingerprint = new string('F', 64)
        };
        var state = new TacticalCandidatePagingState();

        state.ResetFor(first.SemanticFingerprint);
        Assert.Equal(25, state.Visible(group).Count);
        state.ShowMore(group);
        Assert.Equal(30, state.Visible(group).Count);

        state.ResetFor(first.SemanticFingerprint);
        Assert.Equal(30, state.Visible(group).Count);

        state.ResetFor(replacement.SemanticFingerprint);
        Assert.Equal(25, state.Visible(group).Count);
    }

    [Fact]
    public async Task Unavailable_score_is_excluded_instead_of_rendered_as_zero()
    {
        var text = VisibleText(await RenderAsync(Model()));

        Assert.Contains("Finish path", text);
        Assert.Contains("Not included in this result", text);
        Assert.Contains("excluded rather than treated as zero", text);
        Assert.DoesNotContain("0%", text);
    }

    [Fact]
    public void Every_fixed_ui_term_has_distinct_chinese_copy()
    {
        foreach (var key in Enum.GetValues<TacticalCombatUiTextKey>())
        {
            Assert.NotEqual(
                TacticalCombatUiText.Get(TaiwuLanguage.English, key),
                TacticalCombatUiText.Get(TaiwuLanguage.Chinese, key));
        }
    }

    [Fact]
    public void Every_typed_ui_value_has_complete_bilingual_copy()
    {
        AssertBilingual<TacticalPlanStage>(TacticalCombatUiText.Stage);
        AssertBilingual<TacticalCombatRecommendationStatus>(
            TacticalCombatUiText.Status);
        AssertBilingual<RecommendationPolicy>(TacticalCombatUiText.Policy);
        AssertBilingual<TacticalFinishDisposition>(
            (language, value) => TacticalCombatUiText.Finish(language, value));
        AssertBilingual<TacticalConditionPresentationState>(
            TacticalCombatUiText.Condition);
        AssertBilingual<TacticalCandidatePresentationGroup>(
            TacticalCombatUiText.CandidateGroup);
        AssertBilingual<TacticalScoreComponentKind>(TacticalCombatUiText.Score);
        AssertBilingual<TacticalSearchTerminator>(
            TacticalCombatUiText.SearchTerminator);
        AssertBilingual<PracticeDirection>(TacticalCombatUiText.Direction);
        AssertBilingual<TacticalLoadoutAssignmentKind>(
            TacticalCombatUiText.Assignment);
        AssertBilingual<TacticalEvidenceSourceKind>(TacticalCombatUiText.Source);
    }

    [Fact]
    public void Mapper_preserves_partial_conflict_without_exposing_stable_codes()
    {
        var response = EmptyResponse() with
        {
            Status = TacticalCombatRecommendationStatus.PartialEvidence,
            TargetChain = new TacticalTargetChainResponse(
                "historical-version",
                new string('A', 64),
                TacticalRuleSetResolutionStatus.Resolved,
                [new TacticalTransitionRuleResponse(
                    "RAW_TRANSITION_CODE",
                    TacticalRulePurpose.CastSuppression,
                    TacticalTransitionTiming.DuringCast,
                    TacticalRuleApplicability.Conflicting,
                    [],
                    [],
                    [],
                    ["RAW_EVIDENCE_CODE"],
                    "RAW_LIMITATION_CODE",
                    [])],
                []),
            ExecutionContext = new TacticalExecutionContextResponse(
                new string('B', 64),
                TacticalRuleSetResolutionStatus.Resolved,
                [],
                [new TacticalContextFactResponse(
                    "RAW_CONTEXT_CODE",
                    TacticalContextFactState.Conflicting,
                    TacticalContextOrigin.SaveSnapshot,
                    TacticalContextAvailability.FixedForRequest,
                    "RAW_REASON_CODE",
                    [],
                    Value: null)],
                [])
        };

        var model = TacticalCombatViewModelMapper.Map(
            response,
            "霍劍嬋",
            RecommendationPolicy.Balanced,
            new Dictionary<int, string>());

        Assert.Equal(TacticalCombatRecommendationStatus.PartialEvidence,
            model.Status);
        Assert.Contains(model.CriticalGaps, item =>
            item.State == TacticalConditionPresentationState.Conflicting);
        Assert.DoesNotContain(model.CriticalGaps, item =>
            item.Description.English.Contains("RAW_", StringComparison.Ordinal));
    }

    [Fact]
    public void Mapper_uses_typed_step_skill_instead_of_numeric_action_tokens()
    {
        var evidence = new TacticalEvidenceResponse(
            TacticalEvidenceSourceKind.VerifiedRule,
            "evidence:typed-step",
            "historical-version",
            "1.0.0",
            "EXACT_TARGET");
        var response = EmptyResponse() with
        {
            Plan = new TacticalPlanResponse(
                new string('A', 64),
                "historical-version",
                "1.0.0",
                TacticalFinishDisposition.FallbackOnly,
                Facts: [],
                Requirements: [],
                Transitions: [],
                Roles: [],
                Stages:
                [
                    new TacticalPlanStageResponse(
                        TacticalPlanStage.Preparation,
                        TacticalPlanStageState.Supported,
                        "PREPARATION_LIMITATION",
                        [
                            new TacticalPlanStepResponse(
                                "STEP_TYPED_SKILL",
                                1,
                                TacticalStepBranchKind.Primary,
                                ["FACT_TYPED_SKILL"],
                                Requirements: [],
                                ["TRANSITION_TYPED_SKILL"],
                                SkillId: 604,
                                ManualActionIdentity: "ACTION_VERSION_9999",
                                ExpectedPurposeIdentity: "PURPOSE",
                                LimitationIdentity: "LIMITATION",
                                [new TacticalPlanBranchResponse(
                                    "COMPLETE",
                                    TacticalBranchOutcome.Stop,
                                    TargetStep: null)],
                                [evidence])
                        ],
                        [evidence])
                ],
                PreparationChecks: [],
                SharedEvidence: [evidence])
        };

        var model = TacticalCombatViewModelMapper.Map(
            response,
            "Selected target",
            RecommendationPolicy.Balanced,
            new Dictionary<int, string>
            {
                [604] = "Typed skill name",
                [9999] = "Numeric-token decoy"
            });
        var action = Assert.Single(Assert.Single(model.Stages).Steps)
            .ManualAction.English;

        Assert.Contains("Typed skill name", action);
        Assert.DoesNotContain("Numeric-token decoy", action);
    }

    [Fact]
    public void Mapper_groups_every_candidate_decision_and_uses_skill_names()
    {
        var candidates = Enum.GetValues<TacticalCandidateDecision>()
            .Select((decision, index) => Candidate(
                600 + index,
                decision))
            .Append(Candidate(700, TacticalCandidateDecision.Admitted))
            .ToArray();
        var selectedIdentity = candidates[0].Identity;
        var response = EmptyResponse() with
        {
            CandidateDiscovery = new TacticalCandidateDiscoveryResponse(
                new string('C', 64),
                LearnedSkillCount: candidates.Length,
                SupportedRoleCount: candidates.Length,
                ConsideredVerifiedRoleCount: candidates.Length,
                AdmittedVerifiedRoleCount: 1,
                UnsupportedCount: 1,
                candidates,
                [],
                []),
            Search = new TacticalSearchResponse(
                new string('D', 64),
                IsComplete: true,
                IsOptimal: true,
                SearchCoverage(),
                candidates.Select(item =>
                    new TacticalSearchCandidateResponse(
                        item.Identity,
                        item.Decision,
                        [],
                        [],
                        "RAW_REASON",
                        [],
                        DominatedBy: null)).ToArray(),
                [],
                []),
            SelectedLoadout = new TacticalSelectedLoadoutResponse(
                new string('E', 64),
                "selected-loadout",
                TotalScore: 1m,
                [selectedIdentity],
                [],
                new GenericSlotPlanResponse(0, 0, 0, 0, 0),
                Skills: [],
                OptionalAlternatives: [],
                Changes: [])
        };
        var names = candidates.ToDictionary(
            item => item.SkillId,
            item => $"Named skill {item.SkillId}");

        var model = TacticalCombatViewModelMapper.Map(
            response,
            "霍劍嬋",
            RecommendationPolicy.Balanced,
            names);

        Assert.Equal(Enum.GetValues<TacticalCandidatePresentationGroup>(),
            model.CandidateGroups.Select(item => item.Group));
        Assert.All(
            model.CandidateGroups.SelectMany(item => item.Candidates),
            item => Assert.StartsWith("Named skill", item.Name));
        Assert.DoesNotContain(
            model.CandidateGroups.SelectMany(item => item.Candidates),
            item => item.Reason.English.Contains("RAW_", StringComparison.Ordinal));
    }

    [Fact]
    public void Mapper_projects_complete_reference_current_selected_and_role_facts()
    {
        var response = EmptyResponse() with
        {
            ExecutionContext = CompleteExecutionContext(),
            CompleteLoadout = CompleteResponse(),
            LegacyDiagnostic = new TacticalLegacyDiagnosticResponse(
                IsMigrationDiagnostic: true,
                ComparisonReference: "legacy:diagnostic")
        };

        var model = TacticalCombatViewModelMapper.Map(
            response,
            "霍劍嬋",
            RecommendationPolicy.Balanced,
            new Dictionary<int, string> { [604] = "逆金猊鎮魔刀" });

        var complete = Assert.IsType<CompleteLoadoutViewModel>(
            model.CompleteLoadout);
        Assert.True(model.HasLegacyDiagnostic);
        Assert.Equal("ANTI_MAGIC_SOUND_COMPLETE_V1", complete.ReferenceId);
        var attack = Assert.Single(
            complete.Categories,
            item => item.Category == SkillCategory.Attack);
        Assert.Equal((9, 10),
            (attack.Requested!.Used, attack.Requested.Capacity));
        Assert.Equal((8, 10),
            (attack.Current!.Used, attack.Current.Capacity));
        Assert.Equal((9, 10),
            (attack.Selected!.Used, attack.Selected.Capacity));
        var skill = Assert.Single(attack.Skills);
        Assert.Equal("逆金猊鎮魔刀", skill.Name);
        Assert.Equal(CompleteLoadoutDeviationKind.ExactMatch, skill.MatchState);
        Assert.Contains("active attack", skill.Roles[0].English,
            StringComparison.OrdinalIgnoreCase);
        Assert.Equal(8, complete.Universal.Current!.TotalSlots);
        Assert.Equal(0, complete.Universal.Current.Unallocated);
    }

    [Fact]
    public async Task Mapper_and_ui_distinguish_missing_from_confirmed_absence()
    {
        var complete = CompleteResponse() with
        {
            SelectionMode = CompleteLoadoutSelectionMode
                .NoFeasibleCompleteLoadout,
            ExecutionReadiness = CompleteLoadoutExecutionReadinessState
                .NotFeasible,
            SelectedLoadout = null,
            ExactFeasibility = new CompleteLoadoutFeasibilityResponse(
                CompleteLoadoutFeasibilityStatus.Unsatisfied,
                new string('6', 64),
                [
                    new CompleteLoadoutFeasibilityFactResponse(
                        "PROPOSED_WEAPON_EVIDENCE_NOT_SUPPLIED",
                        CompleteLoadoutFeasibilityStatus.Unknown,
                        SkillCategory.Attack,
                        604,
                        CompleteLoadoutHardGateKind.ExecutionRequirements,
                        CompleteLoadoutFeasibilityLimitationKind.None,
                        LimitationCode: null,
                        AffectedReferenceSkillIds: [604],
                        EvidenceReferences: ["TACTICAL_EXECUTION_CONTEXT"]),
                    new CompleteLoadoutFeasibilityFactResponse(
                        "REQUIRED_WEAPON_CONFIRMED_ABSENT",
                        CompleteLoadoutFeasibilityStatus.Unsatisfied,
                        SkillCategory.Attack,
                        686,
                        CompleteLoadoutHardGateKind.ExecutionRequirements,
                        CompleteLoadoutFeasibilityLimitationKind.None,
                        LimitationCode: null,
                        AffectedReferenceSkillIds: [686],
                        EvidenceReferences: ["TACTICAL_EXECUTION_CONTEXT"])
                ])
        };
        var response = EmptyResponse() with { CompleteLoadout = complete };
        var model = TacticalCombatViewModelMapper.Map(
            response,
            "霍劍嬋",
            RecommendationPolicy.Balanced,
            new Dictionary<int, string>
            {
                [604] = "Missing-evidence skill",
                [686] = "Confirmed-absence skill"
            });

        var mapped = Assert.IsType<CompleteLoadoutViewModel>(
            model.CompleteLoadout);
        Assert.Contains(
            mapped.EvidenceGaps,
            gap => gap.ReferenceSkillId == 604
                && gap.Status == CompleteLoadoutFeasibilityStatus.Unknown);
        Assert.Contains(
            mapped.EvidenceGaps,
            gap => gap.ReferenceSkillId == 686
                && gap.Status
                    == CompleteLoadoutFeasibilityStatus.Unsatisfied);

        var text = VisibleText(await RenderAsync(model));
        Assert.Contains("Evidence unavailable", text);
        Assert.Contains("needs evidence that is not currently available", text);
        Assert.Contains("Unsatisfied", text);
        Assert.Contains("does not satisfy a verified hard requirement", text);
    }

    private static TacticalCombatViewModel Model() => new(
        TacticalCombatRecommendationStatus.Success,
        "霍劍嬋",
        RecommendationPolicy.Balanced,
        DateTimeOffset.Parse("2026-08-20T12:00:00Z"),
        DateTimeOffset.Parse("2026-08-20T11:59:00Z"),
        "0.0.0.0-HISTORICAL",
        TacticalFinishDisposition.FallbackOnly,
        SelectedLoadout: null,
        Enum.GetValues<TacticalPlanStage>().Select(Stage).ToArray(),
        [Gap(TacticalConditionPresentationState.Conflicting)],
        Search(isComplete: true, TacticalSearchTerminator.None, 0),
        Scores(),
        CandidateGroups(),
        [Evidence()],
        "ABCDEF123456");

    private static CompleteLoadoutViewModel CompleteLoadout(
        CompleteLoadoutSelectionMode mode,
        bool withinBounds = false,
        CompleteLoadoutSearchCompletenessState searchState =
            CompleteLoadoutSearchCompletenessState.Exhaustive)
    {
        var budgets = new Dictionary<SkillCategory, (int used, int capacity)>
        {
            [SkillCategory.Neigong] = (6, 6),
            [SkillCategory.Attack] = (9, 10),
            [SkillCategory.Agility] = (7, 7),
            [SkillCategory.Defense] = (8, 9),
            [SkillCategory.Assistance] = (4, 4)
        };
        var categories = Enum.GetValues<SkillCategory>()
            .Select(category =>
            {
                var budget = budgets[category];
                IReadOnlyList<CompleteLoadoutSkillViewModel> skills =
                    category == SkillCategory.Attack
                        ?
                        [
                            new CompleteLoadoutSkillViewModel(
                                604,
                                604,
                                "Selected attack skill",
                                "Selected attack skill",
                                category,
                                PracticeDirection.Reverse,
                                3,
                                mode == CompleteLoadoutSelectionMode
                                    .ExactReference
                                        ? CompleteLoadoutDeviationKind.ExactMatch
                                        : CompleteLoadoutDeviationKind.Replacement,
                                IsSelected: mode != CompleteLoadoutSelectionMode
                                    .NoFeasibleCompleteLoadout,
                                [new BilingualText(
                                    "Verified active attack role",
                                    "已驗證的主動摧破角色")],
                                new BilingualText(
                                    "Matches or replaces the affected reference item through verified evidence.",
                                    "依已驗證證據符合或替代受影響的參考功法。"))
                        ]
                        : [];
                return new CompleteLoadoutCategoryViewModel(
                    category,
                    new CompleteLoadoutBudgetViewModel(
                        budget.used,
                        budget.capacity,
                        budget.capacity - budget.used),
                    new CompleteLoadoutBudgetViewModel(
                        Math.Max(0, budget.used - 1),
                        budget.capacity,
                        budget.capacity - Math.Max(0, budget.used - 1)),
                    mode == CompleteLoadoutSelectionMode
                        .NoFeasibleCompleteLoadout
                            ? null
                            : new CompleteLoadoutBudgetViewModel(
                                budget.used,
                                budget.capacity,
                                budget.capacity - budget.used),
                    skills);
            })
            .ToArray();
        var universal = new CompleteLoadoutUniversalViewModel(
            8, 2, 4, 0, 2, 0);
        var deviations = mode == CompleteLoadoutSelectionMode.ExactReference
            ? Array.Empty<CompleteLoadoutDeviationViewModel>()
            :
            [
                new CompleteLoadoutDeviationViewModel(
                    CompleteLoadoutDeviationKind.Replacement,
                    SkillCategory.Attack,
                    601,
                    604,
                    new BilingualText(
                        "Selected attack skill replaces the requested attack skill.",
                        "所選摧破功法替代要求的摧破功法。"),
                    new BilingualText(
                        "This difference belongs to the authoritative selected result.",
                        "此差異屬於目前的權威所選結果。"))
            ];
        var evidence = mode == CompleteLoadoutSelectionMode.ExactReference
            ? Array.Empty<CompleteLoadoutEvidenceGapViewModel>()
            :
            [
                new CompleteLoadoutEvidenceGapViewModel(
                    CompleteLoadoutFeasibilityStatus.Unsatisfied,
                    SkillCategory.Attack,
                    601,
                    new BilingualText(
                        "The requested attack skill does not satisfy a verified hard requirement.",
                        "要求的摧破功法不符合一項已驗證的硬性需求。"),
                    new BilingualText(
                        "Change the affected skill or preparation, then calculate again.",
                        "請調整受影響的功法或準備，再重新計算。"))
            ];
        return new CompleteLoadoutViewModel(
            new string('9', 64),
            "ANTI_MAGIC_SOUND_COMPLETE_V1",
            mode,
            mode == CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout
                ? CompleteLoadoutExecutionReadinessState.NotFeasible
                : CompleteLoadoutExecutionReadinessState.ReadyNow,
            withinBounds,
            categories,
            new CompleteLoadoutUniversalComparisonViewModel(
                universal,
                new CompleteLoadoutUniversalViewModel(8, 1, 4, 1, 2, 0),
                mode == CompleteLoadoutSelectionMode
                    .NoFeasibleCompleteLoadout
                        ? null
                        : universal),
            deviations,
            ManualPreparation: [],
            Search: new CompleteLoadoutSearchViewModel(
                searchState,
                searchState
                    == CompleteLoadoutSearchCompletenessState.Exhaustive,
                ReferenceItemCount: 24,
                CandidateUniverseCount: 84,
                ExploredCombinationCount: 31,
                FeasibleCandidateCount: mode
                    == CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout
                        ? 0
                        : 9,
                RetainedCandidateCount: mode
                    == CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout
                        ? 0
                        : 9,
                searchState == CompleteLoadoutSearchCompletenessState.Bounded
                    ? [CompleteLoadoutSearchTerminationKind.CombinationLimit]
                    : [],
                searchState == CompleteLoadoutSearchCompletenessState.Bounded
                    ? new BilingualText(
                        "Increase the affected bound and calculate again.",
                        "請提高受影響的限制並重新計算。")
                    : new BilingualText(
                        "The complete search finished within all configured limits.",
                        "完整搜尋已在所有設定限制內完成。")),
            EvidenceGaps: evidence);
    }

    private static TacticalSelectedLoadoutViewModel SelectedLoadout() => new(
        new string('E', 64),
        88m,
        [
            new TacticalLoadoutCategoryViewModel(
                SkillCategory.Neigong, 0, 6, 0),
            new TacticalLoadoutCategoryViewModel(
                SkillCategory.Attack, 2, 10, 1),
            new TacticalLoadoutCategoryViewModel(
                SkillCategory.Agility, 0, 7, 3),
            new TacticalLoadoutCategoryViewModel(
                SkillCategory.Defense, 2, 9, 1),
            new TacticalLoadoutCategoryViewModel(
                SkillCategory.Assistance, 0, 4, 3)
        ],
        new GenericSlotAllocation(8, 1, 3, 1, 3),
        [
            new TacticalLoadoutSkillViewModel(
                604,
                "Reverse suppression",
                SkillCategory.Attack,
                PracticeDirection.Reverse,
                2,
                TacticalLoadoutAssignmentKind.MainActiveAttack,
                0,
                true,
                new BilingualText("Verified.", "已驗證。")),
            new TacticalLoadoutSkillViewModel(
                686,
                "Recovery cast",
                SkillCategory.Attack,
                PracticeDirection.Reverse,
                2,
                TacticalLoadoutAssignmentKind.ActiveAttack,
                3,
                true,
                new BilingualText("Verified.", "已驗證。")),
            new TacticalLoadoutSkillViewModel(
                303,
                "Defense backup",
                SkillCategory.Defense,
                PracticeDirection.Reverse,
                2,
                TacticalLoadoutAssignmentKind.SwitchOnlyBackup,
                0,
                false,
                new BilingualText("Switch only.", "只供切換。"))
        ],
        OptionalAlternatives: [],
        [new TacticalLoadoutChangeViewModel(
            TacticalPreparationCheckKind.Weapon,
            new BilingualText(
                "Equip weapon type 9 manually.",
                "手動裝備武器類型 9。"))]);

    private static TacticalCombatResponse EmptyResponse() => new(
        TacticalCombatRecommendationStatus.Success,
        "RAW_TOP_REASON",
        HasTacticalPlan: false,
        new TacticalRecommendationIdentityResponse(
            new string('A', 64),
            new string('B', 64),
            new string('C', 64),
            new string('D', 64),
            CandidateFingerprint: null,
            new string('E', 64),
            new string('F', 64),
            SelectedLoadoutFingerprint: null,
            PlanFingerprint: null,
            new string('1', 64)),
        new TacticalSnapshotSummaryResponse(
            DateTimeOffset.Parse("2026-08-20T12:00:00Z"),
            LatestObservationAtUtc: null,
            new string('A', 64),
            new string('B', 64),
            "historical-version"),
        TargetChain: null,
        ExecutionContext: null,
        CandidateDiscovery: null,
        Search: null,
        Scoring: null,
        SelectedLoadout: null,
        Plan: null,
        new TacticalDiagnosticsResponse(
            new TacticalRecommendationWorkCountsResponse(
                1, 1, 1, 1, 1, 1, 1, 1, 0),
            SearchElapsedMilliseconds: null,
            CapturedAtUtc: null,
            LatestObservationAtUtc: null));

    private static TacticalExecutionContextResponse CompleteExecutionContext()
        => new(
            new string('7', 64),
            TacticalRuleSetResolutionStatus.Resolved,
            [],
            [
                new TacticalContextFactResponse(
                    "SLOT_BUDGETS",
                    TacticalContextFactState.Available,
                    TacticalContextOrigin.SaveSnapshot,
                    TacticalContextAvailability.FixedForRequest,
                    "SLOT_BUDGETS_CAPTURED",
                    [],
                    new TacticalContextValueResponse(
                        "SLOT_BUDGETS",
                        SlotBudgets:
                        [
                            new TacticalSlotBudgetResponse(
                                SkillCategory.Neigong, true, 5, 6, null),
                            new TacticalSlotBudgetResponse(
                                SkillCategory.Attack, true, 8, 10, null),
                            new TacticalSlotBudgetResponse(
                                SkillCategory.Agility, true, 6, 7, null),
                            new TacticalSlotBudgetResponse(
                                SkillCategory.Defense, true, 7, 9, null),
                            new TacticalSlotBudgetResponse(
                                SkillCategory.Assistance, true, 3, 4, null)
                        ])),
                new TacticalContextFactResponse(
                    "UNIVERSAL_SLOT_ALLOCATION",
                    TacticalContextFactState.Available,
                    TacticalContextOrigin.SaveSnapshot,
                    TacticalContextAvailability.FixedForRequest,
                    "UNIVERSAL_SLOT_ALLOCATION_CAPTURED",
                    [],
                    new TacticalContextValueResponse(
                        "UNIVERSAL_SLOT_ALLOCATION",
                        UniversalSlots: new GenericSlotPlanResponse(
                            8, 2, 4, 0, 2)))
            ],
            Proposed: []);

    private static CompleteLoadoutResponse CompleteResponse()
    {
        var budgets = new[]
        {
            new CompleteLoadoutBudgetResponse(
                SkillCategory.Neigong, 6, 6, 0),
            new CompleteLoadoutBudgetResponse(
                SkillCategory.Attack, 9, 10, 1),
            new CompleteLoadoutBudgetResponse(
                SkillCategory.Agility, 7, 7, 0),
            new CompleteLoadoutBudgetResponse(
                SkillCategory.Defense, 8, 9, 1),
            new CompleteLoadoutBudgetResponse(
                SkillCategory.Assistance, 4, 4, 0)
        };
        var universal = new CompleteLoadoutUniversalResponse(
            8, 2, 4, 0, 2, 0);
        var referenceItem = new CompleteLoadoutReferenceItemResponse(
            604,
            SkillCategory.Attack,
            CompleteLoadoutDirectionRequirementState.Exact,
            PracticeDirection.Reverse,
            CompleteLoadoutEffectiveCostState.Known,
            3,
            [new CompleteLoadoutRoleIntentResponse(
                CompleteLoadoutRoleIntentKind.Tactical,
                "VERIFIED_ATTACK_ROLE",
                SkillCategory.Attack,
                "ATTACK_ROLE")]);
        var selectedSkill = new CompleteLoadoutSkillResponse(
            604,
            SkillCategory.Attack,
            PracticeDirection.Reverse,
            3,
            [new CompleteLoadoutRoleAssignmentResponse(
                "ATTACK_ROLE",
                TacticalRoleUseKind.ActiveAttack)]);
        return new CompleteLoadoutResponse(
            new string('9', 64),
            CompleteLoadoutSelectionMode.ExactReference,
            CompleteLoadoutExecutionReadinessState.ReadyNow,
            IsClosestFoundWithinBounds: false,
            new CompleteLoadoutReferenceResponse(
                CompleteLoadoutReferenceSourceKind.VerifiedTargetObjective,
                "ANTI_MAGIC_SOUND_COMPLETE_V1",
                "historical-version",
                new string('8', 64),
                CompleteLoadoutPreparationHorizon.VerifiedManualPreparation,
                [referenceItem],
                budgets,
                universal),
            new CompleteLoadoutFeasibilityResponse(
                CompleteLoadoutFeasibilityStatus.Satisfied,
                new string('6', 64),
                []),
            new CompleteSelectedLoadoutResponse(
                new string('5', 64),
                budgets.Select(budget =>
                    new CompleteLoadoutCategoryResponse(
                        budget.Category,
                        budget,
                        budget.Category == SkillCategory.Attack
                            ? [selectedSkill]
                            : [])).ToArray(),
                universal,
                ActiveDefenseSkillId: null,
                ActiveAgilitySkillId: null,
                TacticalCoverage: []),
            [new CompleteLoadoutDeviationResponse(
                CompleteLoadoutDeviationKind.ExactMatch,
                "EXACT_MATCH",
                SkillCategory.Attack,
                ReferenceSkillId: 604,
                PracticeDirection.Reverse,
                SelectedSkillId: 604,
                PracticeDirection.Reverse,
                ExpectedBudget: null,
                SelectedBudget: null,
                ExpectedUniversal: null,
                SelectedUniversal: null,
                UnresolvedStatus: null,
                EvidenceReferences: [])],
            ManualPreparation: [],
            new CompleteLoadoutSearchCompletenessResponse(
                CompleteLoadoutSearchCompletenessState.Exhaustive,
                ReasonCode: null,
                IsExhaustive: true),
            new CompleteLoadoutSearchCoverageResponse(
                MaximumReferenceItems: 32,
                MaximumDeterministicVariants: 128,
                MaximumOptions: 32,
                MaximumExploredCombinations: 65_536,
                MaximumElapsedMilliseconds: 2_000,
                MaximumResults: 256,
                ReferenceItemCount: 1,
                ExactReferenceEvaluated: true,
                CandidateDiscoveryCompleted: true,
                GeneratedDeterministicVariantCount: 0,
                EvaluatedDeterministicVariantCount: 0,
                CandidateUniverseCount: 1,
                SearchedOptionCount: 1,
                ExploredCombinationCount: 1,
                FeasibleCandidateCount: 1,
                RetainedCandidateCount: 1,
                Terminations: [],
                ElapsedMilliseconds: 1));
    }

    private static TacticalCandidateResponse Candidate(
        int skillId,
        TacticalCandidateDecision decision) => new(
            $"{skillId}:REVERSE",
            skillId,
            SkillCategory.Attack,
            PracticeDirection.Reverse,
            RequiresBreakthrough: false,
            IsCurrentlyEquipped: false,
            decision == TacticalCandidateDecision.Unsupported
                ? TacticalCandidateSupportState.UnsupportedEffect
                : TacticalCandidateSupportState.VerifiedRole,
            decision switch
            {
                TacticalCandidateDecision.Admitted =>
                    TacticalCandidateAdmissionState.Admitted,
                TacticalCandidateDecision.Rejected =>
                    TacticalCandidateAdmissionState.Infeasible,
                TacticalCandidateDecision.Unsupported =>
                    TacticalCandidateAdmissionState.Unsupported,
                _ => TacticalCandidateAdmissionState.RetainedOnly
            },
            decision,
            IntegerFact(),
            IntegerFact(),
            Role: null,
            Gates: []);

    private static TacticalIntegerFactResponse IntegerFact() => new(
        TacticalContextFactState.Available,
        Value: 1,
        "VALUE_AVAILABLE",
        []);

    private static TacticalSearchCoverageResponse SearchCoverage() => new(
        new TacticalSearchBoundsResponse(16, 100, 2000, 25),
        CandidateUniverseCount: 5,
        RoleSupportedCount: 4,
        AdmittedCount: 1,
        RejectedCount: 1,
        UnsupportedCount: 1,
        IrrelevantCount: 1,
        DominatedCount: 1,
        SearchedOptionCount: 1,
        ExploredCombinationCount: 1,
        FeasibleResultCount: 1,
        RetainedResultCount: 1,
        TacticalSearchTerminator.None,
        ElapsedMilliseconds: 1,
        new string('A', 64),
        []);

    private static TacticalStageViewModel Stage(TacticalPlanStage stage)
    {
        if (stage == TacticalPlanStage.Finish)
        {
            return new TacticalStageViewModel(
                stage,
                TacticalPlanStageState.Unsupported,
                new BilingualText(
                    "Finish evidence unavailable; no finish action is inferred.",
                    "缺少收尾證據；不推測任何收尾操作。"),
                []);
        }

        var conditionState = stage == TacticalPlanStage.Fallback
            ? TacticalConditionPresentationState.Fallback
            : stage == TacticalPlanStage.TargetStateResponse
                ? TacticalConditionPresentationState.NeedsConfirmation
                : TacticalConditionPresentationState.Confirmed;
        return new TacticalStageViewModel(
            stage,
            TacticalPlanStageState.Supported,
            new BilingualText("Use only as listed.", "只依列示內容使用。"),
            [Step(stage, conditionState)]);
    }

    private static TacticalStepViewModel Step(
        TacticalPlanStage stage,
        TacticalConditionPresentationState state) => new(
            Order: 1,
            stage == TacticalPlanStage.Fallback
                ? TacticalStepBranchKind.Fallback
                : TacticalStepBranchKind.Conditional,
            state,
            new BilingualText(
                "Confirm the listed condition before acting.",
                "操作前請確認列出的條件。"),
            new BilingualText(
                "Use 金貌玉魄 manually.",
                "請手動使用金貌玉魄。"),
            new BilingualText(
                "Use the verified suppression purpose.",
                "使用已驗證的壓制用途。"),
            new BilingualText(
                "No result is guaranteed.",
                "不保證任何結果。"),
            [new TacticalRequirementViewModel(
                state == TacticalConditionPresentationState.NeedsConfirmation
                    ? TacticalRequirementOutcome.Unknown
                    : TacticalRequirementOutcome.Satisfied,
                new BilingualText(
                    "Confirm this typed prerequisite.",
                    "請確認此型別化前置需求。"))],
            [Evidence()]);

    private static TacticalGapViewModel Gap(
        TacticalConditionPresentationState state) => new(
            state,
            new BilingualText(
                "A target condition needs review.",
                "需要檢查一項目標條件。"),
            new BilingualText(
                "Dependent steps remain conditional.",
                "依賴此條件的步驟維持條件式。"));

    private static TacticalSearchSummaryViewModel Search(
        bool isComplete,
        TacticalSearchTerminator terminator,
        int bound) => new(
            isComplete,
            Considered: 84,
            Admitted: 7,
            Rejected: 4,
            Unsupported: 2,
            Irrelevant: 1,
            Dominated: 2,
            Explored: 31,
            Feasible: 9,
            Retained: 9,
            terminator,
            bound);

    private static TacticalScoreComponentViewModel[] Scores() =>
    [
        new(
            TacticalScoreComponentKind.CausalValue,
            TacticalScoreComponentState.Available,
            BaseWeight: 40,
            AppliedWeight: 50m,
            NormalizedValue: 0.75m,
            Contribution: 37.5m,
            new BilingualText(
                "Supported chain contribution.",
                "受支援的因果鏈貢獻。"),
            new BilingualText(
                "Applies only to this result.",
                "只適用於此結果。")),
        new(
            TacticalScoreComponentKind.FinishPath,
            TacticalScoreComponentState.Unavailable,
            BaseWeight: 20,
            AppliedWeight: null,
            NormalizedValue: null,
            Contribution: null,
            new BilingualText(
                "Separately supported finish route.",
                "另行支援的收尾路徑。"),
            new BilingualText(
                "Evidence is unavailable, so this component is excluded rather than treated as zero.",
                "證據無法取得，因此排除此項，而非視為零。"))
    ];

    private static TacticalCandidateGroupViewModel[] CandidateGroups() =>
    [
        new(
            TacticalCandidatePresentationGroup.Selected,
            [new TacticalCandidateViewModel(
                "金貌玉魄",
                SkillCategory.Attack,
                PracticeDirection.Reverse,
                RequiresBreakthrough: false,
                new BilingualText("Selected option.", "所選方案。"))]),
        new(
            TacticalCandidatePresentationGroup.Unsupported,
            [new TacticalCandidateViewModel(
                "未支援功法",
                SkillCategory.Defense,
                PracticeDirection.Direct,
                RequiresBreakthrough: false,
                new BilingualText("Unsupported role.", "不支援的角色。"))])
    ];

    private static TacticalEvidenceSummaryViewModel Evidence() => new(
        TacticalEvidenceSourceKind.VerifiedRule,
        "0.0.0.0-HISTORICAL",
        "TACTICAL_COMBAT_RULES@1.0.0",
        new BilingualText("Exact-target scope", "精確目標範圍"));

    private static async Task<string> RenderAsync(
        TacticalCombatViewModel? model,
        TaiwuLanguage language = TaiwuLanguage.English,
        TacticalPlanSurfaceState surfaceState =
            TacticalPlanSurfaceState.Ready)
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddLogging();
        serviceCollection.AddSingleton(Substitute.For<IJSRuntime>());
        using var services = serviceCollection.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(
            services,
            services.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<
                TacticalCombatPlanComponent>(ParameterView.FromDictionary(
                new Dictionary<string, object?>
                {
                    [nameof(TacticalCombatPlanComponent.Model)] = model,
                    [nameof(TacticalCombatPlanComponent.Language)] = language,
                    [nameof(TacticalCombatPlanComponent.SurfaceState)] =
                        surfaceState
                }));
            return output.ToHtmlString();
        });
    }

    private static string VisibleText(string html)
    {
        var withoutTags = Tags().Replace(html, " ");
        return Whitespace().Replace(WebUtility.HtmlDecode(withoutTags), " ")
            .Trim();
    }

    private static void AssertBilingual<T>(
        Func<TaiwuLanguage, T, string> getText)
        where T : struct, Enum
    {
        foreach (var value in Enum.GetValues<T>())
        {
            var english = getText(TaiwuLanguage.English, value);
            var chinese = getText(TaiwuLanguage.Chinese, value);
            Assert.False(string.IsNullOrWhiteSpace(english));
            Assert.False(string.IsNullOrWhiteSpace(chinese));
            Assert.NotEqual(english, chinese);
        }
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
