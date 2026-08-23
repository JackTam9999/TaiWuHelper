using TaiWu.Application.TacticalCombat;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.CombatRecommendations;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;
using TaiWuAPI.Contracts.CombatRecommendations;

namespace TaiWuAPI.Presentation;

public static class TacticalCombatViewModelMapper
{
    public static TacticalCombatViewModel Map(
        TacticalCombatRecommendationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var legacy = result.LegacyRecommendation
            ?? throw new ArgumentException(
                "A tactical presentation requires its coherent legacy recommendation.",
                nameof(result));
        var skillNames = legacy.Snapshot.Player.LearnedSkills.ToDictionary(
            item => item.SkillId,
            item => item.DisplayName.IsAvailable
                ? item.DisplayName.Value
                : "Unnamed skill");
        var targetName = legacy.Snapshot.Target.DisplayName.IsAvailable
            ? legacy.Snapshot.Target.DisplayName.Value
            : "Selected target";
        return Map(
            TacticalCombatResponseMapper.Map(result),
            targetName,
            legacy.RequestedPolicy,
            skillNames);
    }

    internal static TacticalCombatViewModel Map(
        TacticalCombatResponse response,
        string targetName,
        RecommendationPolicy policy,
        IReadOnlyDictionary<int, string> skillNames)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetName);
        ArgumentNullException.ThrowIfNull(skillNames);

        var transitionPurposes = response.TargetChain?.Transitions
            .ToDictionary(item => item.Identity, item => item.Purpose,
                StringComparer.Ordinal)
            ?? new Dictionary<string, TacticalRulePurpose>(
                StringComparer.Ordinal);
        var stages = response.Plan?.Stages
            .Select(stage => MapStage(
                stage,
                transitionPurposes,
                skillNames))
            .ToArray() ?? [];
        var selectedScore = response.Scoring?.RankedCandidates
            .FirstOrDefault(item => string.Equals(
                item.CandidateIdentity,
                response.SelectedLoadout?.CandidateIdentity,
                StringComparison.Ordinal))
            ?? response.Scoring?.RankedCandidates.FirstOrDefault();
        var evidence = CollectEvidence(response)
            .DistinctBy(item => (
                item.Source,
                item.GameDataVersion,
                item.RuleVersion,
                item.ScopeIdentity))
            .Select(MapEvidence)
            .ToArray();

        return new TacticalCombatViewModel(
            response.Status,
            targetName.Trim(),
            response.Scoring?.Policy ?? policy,
            response.Snapshot?.CapturedAtUtc,
            response.Snapshot?.LatestObservationAtUtc,
            response.Snapshot?.GameDataVersion,
            response.Plan?.FinishDisposition,
            MapSelectedLoadout(response.SelectedLoadout, skillNames),
            stages,
            MapGaps(response),
            response.Search is null ? null : MapSearch(response.Search),
            selectedScore?.Components.Select(MapScore).ToArray() ?? [],
            MapCandidates(response, skillNames),
            evidence,
            response.Identity?.SemanticFingerprint ?? "—",
            MapCompleteLoadout(
                response.CompleteLoadout,
                response.ExecutionContext,
                skillNames),
            response.LegacyDiagnostic?.IsMigrationDiagnostic == true);
    }

    private static CompleteLoadoutViewModel? MapCompleteLoadout(
        CompleteLoadoutResponse? result,
        TacticalExecutionContextResponse? context,
        IReadOnlyDictionary<int, string> skillNames)
    {
        if (result is null)
        {
            return null;
        }

        var currentBudgets = context?.Current.FirstOrDefault(item =>
                string.Equals(
                    item.Identity,
                    "SLOT_BUDGETS",
                    StringComparison.Ordinal))
            ?.Value?.SlotBudgets?.ToDictionary(item => item.Category)
            ?? new Dictionary<SkillCategory, TacticalSlotBudgetResponse>();
        var currentUniversal = context?.Current.FirstOrDefault(item =>
                string.Equals(
                    item.Identity,
                    "UNIVERSAL_SLOT_ALLOCATION",
                    StringComparison.Ordinal))
            ?.Value?.UniversalSlots;
        var requestedBudgets = result.Reference.CategoryBudgets
            .ToDictionary(item => item.Category);
        var selectedCategories = result.SelectedLoadout?.Categories
            .ToDictionary(item => item.Category)
            ?? new Dictionary<SkillCategory, CompleteLoadoutCategoryResponse>();
        var referenceItems = result.Reference.Items
            .ToDictionary(item => item.SkillId);
        var categories = Enum.GetValues<SkillCategory>()
            .Select(category =>
            {
                requestedBudgets.TryGetValue(category, out var requested);
                currentBudgets.TryGetValue(category, out var current);
                selectedCategories.TryGetValue(category, out var selected);
                return new CompleteLoadoutCategoryViewModel(
                    category,
                    requested is null ? null : MapBudget(requested),
                    current is null
                        ? null
                        : new CompleteLoadoutBudgetViewModel(
                            current.Used,
                            current.Capacity,
                            current.Used.HasValue
                                ? current.Capacity - current.Used.Value
                                : null),
                    selected is null ? null : MapBudget(selected.Budget),
                    MapCompleteSkills(
                        category,
                        result,
                        referenceItems,
                        skillNames));
            })
            .ToArray();

        return new CompleteLoadoutViewModel(
            result.SelectedLoadout?.Fingerprint ?? result.Fingerprint,
            result.Reference.ReferenceId,
            result.SelectionMode,
            result.ExecutionReadiness,
            result.IsClosestFoundWithinBounds,
            categories,
            new CompleteLoadoutUniversalComparisonViewModel(
                result.Reference.UniversalAllocation is null
                    ? null
                    : MapUniversal(result.Reference.UniversalAllocation),
                currentUniversal is null
                    ? null
                    : new CompleteLoadoutUniversalViewModel(
                        currentUniversal.TotalAvailable,
                        currentUniversal.Attack,
                        currentUniversal.Agility,
                        currentUniversal.Defense,
                        currentUniversal.Assistance,
                        currentUniversal.TotalAvailable
                            - currentUniversal.Attack
                            - currentUniversal.Agility
                            - currentUniversal.Defense
                            - currentUniversal.Assistance),
                result.SelectedLoadout is null
                    ? null
                    : MapUniversal(
                        result.SelectedLoadout.UniversalAllocation)),
            result.Deviations
                .Where(item => item.Kind != CompleteLoadoutDeviationKind.ExactMatch)
                .Select(item => MapDeviation(item, skillNames))
                .ToArray(),
            result.ManualPreparation
                .Select(item => MapManualStep(item, skillNames))
                .ToArray(),
            MapCompleteSearch(result),
            result.ExactFeasibility.Facts
                .Where(item => item.Status
                    != CompleteLoadoutFeasibilityStatus.Satisfied)
                .Select(item => MapEvidenceGap(item, skillNames))
                .ToArray());
    }

    private static CompleteLoadoutBudgetViewModel MapBudget(
        CompleteLoadoutBudgetResponse budget) => new(
            budget.Used,
            budget.Capacity,
            budget.Remaining);

    private static CompleteLoadoutUniversalViewModel MapUniversal(
        CompleteLoadoutUniversalResponse allocation) => new(
            allocation.TotalSlots,
            allocation.Attack,
            allocation.Agility,
            allocation.Defense,
            allocation.Assistance,
            allocation.Unallocated);

    private static IReadOnlyList<CompleteLoadoutSkillViewModel>
        MapCompleteSkills(
            SkillCategory category,
            CompleteLoadoutResponse result,
            IReadOnlyDictionary<int, CompleteLoadoutReferenceItemResponse>
                referenceItems,
            IReadOnlyDictionary<int, string> skillNames)
    {
        var rows = new List<CompleteLoadoutSkillViewModel>();
        var selected = result.SelectedLoadout?.Categories
            .FirstOrDefault(item => item.Category == category)?.Skills ?? [];
        foreach (var skill in selected)
        {
            var deviation = result.Deviations
                .Where(item => item.SelectedSkillId == skill.SkillId)
                .OrderBy(item => DeviationPriority(item.Kind))
                .FirstOrDefault();
            var referenceId = deviation?.ReferenceSkillId
                ?? (referenceItems.ContainsKey(skill.SkillId)
                    ? skill.SkillId
                    : (int?)null);
            rows.Add(new CompleteLoadoutSkillViewModel(
                skill.SkillId,
                referenceId,
                SkillName(skill.SkillId, skillNames),
                referenceId.HasValue
                    ? SkillName(referenceId.Value, skillNames)
                    : null,
                skill.Category,
                skill.Direction,
                skill.EffectiveCost,
                deviation?.Kind ?? CompleteLoadoutDeviationKind.ExactMatch,
                IsSelected: true,
                skill.Roles.Count > 0
                    ? skill.Roles.Select(MapRole).ToArray()
                    : [ContributionReason(skill.Category)],
                SkillExplanation(
                    deviation?.Kind ?? CompleteLoadoutDeviationKind.ExactMatch,
                    referenceId,
                    skill.SkillId,
                    skillNames)));
        }

        var representedReferences = rows
            .Where(item => item.ReferenceSkillId.HasValue)
            .Select(item => item.ReferenceSkillId!.Value)
            .ToHashSet();
        foreach (var reference in result.Reference.Items.Where(item =>
                     item.Category == category
                     && !representedReferences.Contains(item.SkillId)))
        {
            var deviation = result.Deviations
                .Where(item => item.ReferenceSkillId == reference.SkillId)
                .OrderBy(item => DeviationPriority(item.Kind))
                .FirstOrDefault();
            var kind = deviation?.Kind
                ?? CompleteLoadoutDeviationKind.UnresolvedEvidence;
            rows.Add(new CompleteLoadoutSkillViewModel(
                reference.SkillId,
                reference.SkillId,
                SkillName(reference.SkillId, skillNames),
                SkillName(reference.SkillId, skillNames),
                reference.Category,
                reference.Direction,
                reference.EffectiveCost,
                kind,
                IsSelected: false,
                reference.RoleIntents.Count > 0
                    ? reference.RoleIntents.Select(MapRoleIntent).ToArray()
                    : [ContributionReason(reference.Category)],
                SkillExplanation(
                    kind,
                    reference.SkillId,
                    selectedSkillId: null,
                    skillNames)));
        }

        return rows
            .OrderBy(item => item.IsSelected ? 0 : 1)
            .ThenBy(item => item.SkillId)
            .ToArray();
    }

    private static int DeviationPriority(CompleteLoadoutDeviationKind kind) =>
        kind switch
        {
            CompleteLoadoutDeviationKind.Replacement => 0,
            CompleteLoadoutDeviationKind.DirectionChange => 1,
            CompleteLoadoutDeviationKind.EffectiveCostChange => 2,
            CompleteLoadoutDeviationKind.SelectedExtra => 3,
            CompleteLoadoutDeviationKind.Omission => 4,
            CompleteLoadoutDeviationKind.UnresolvedEvidence => 5,
            CompleteLoadoutDeviationKind.ExactMatch => 6,
            _ => 7
        };

    private static BilingualText MapRole(
        CompleteLoadoutRoleAssignmentResponse role) => role.UseKind switch
        {
            TacticalRoleUseKind.EquippedPassive => new(
                "Verified equipped passive contribution",
                "已驗證的裝備被動貢獻"),
            TacticalRoleUseKind.ActiveAttack => new(
                "Verified active attack role",
                "已驗證的主動摧破角色"),
            TacticalRoleUseKind.ActiveDefense => new(
                "Verified active defense role",
                "已驗證的主動護體角色"),
            TacticalRoleUseKind.ActiveAgility => new(
                "Verified active agility role",
                "已驗證的主動輕靈角色"),
            TacticalRoleUseKind.PersistentState => new(
                "Verified persistent-state role",
                "已驗證的持續狀態角色"),
            TacticalRoleUseKind.SwitchOnlyBackup => new(
                "Verified switch-only backup role",
                "已驗證的切換備用角色"),
            TacticalRoleUseKind.OpeningUse => new(
                "Verified opening role",
                "已驗證的開場角色"),
            _ => new(
                "Verified tactical contribution",
                "已驗證的戰術貢獻")
        };

    private static BilingualText MapRoleIntent(
        CompleteLoadoutRoleIntentResponse role) => role.Kind switch
        {
            CompleteLoadoutRoleIntentKind.Tactical => new(
                "Requested verified tactical role",
                "要求的已驗證戰術角色"),
            CompleteLoadoutRoleIntentKind.CategoryCapacity => new(
                "Requested category-capacity contribution",
                "要求的類別容量貢獻"),
            CompleteLoadoutRoleIntentKind.UniversalCapacity => new(
                "Requested universal-slot contribution",
                "要求的萬用格貢獻"),
            CompleteLoadoutRoleIntentKind.ReferenceParityOnly => new(
                "Reference-parity contribution only",
                "僅供參考配置一致性的貢獻"),
            _ => new("Requested contribution", "要求的貢獻")
        };

    private static BilingualText ContributionReason(SkillCategory category) =>
        category == SkillCategory.Neigong
            ? new(
                "Verified inner-power contribution only",
                "僅提供已驗證的內功貢獻")
            : new(
                "Verified category contribution only",
                "僅提供已驗證的類別貢獻");

    private static BilingualText SkillExplanation(
        CompleteLoadoutDeviationKind kind,
        int? referenceSkillId,
        int? selectedSkillId,
        IReadOnlyDictionary<int, string> skillNames)
    {
        var reference = referenceSkillId.HasValue
            ? SkillName(referenceSkillId.Value, skillNames)
            : null;
        var selected = selectedSkillId.HasValue
            ? SkillName(selectedSkillId.Value, skillNames)
            : null;
        return kind switch
        {
            CompleteLoadoutDeviationKind.ExactMatch => new(
                "Matches the requested skill, direction, and verified cost.",
                "符合要求的功法、方向及已驗證成本。"),
            CompleteLoadoutDeviationKind.DirectionChange => new(
                $"{selected} is retained with a different verified practice direction.",
                $"保留{selected}，但改用不同的已驗證修習方向。"),
            CompleteLoadoutDeviationKind.EffectiveCostChange => new(
                $"{selected} is retained with its current verified effective cost.",
                $"保留{selected}，並採用目前已驗證的有效成本。"),
            CompleteLoadoutDeviationKind.Replacement => new(
                $"{selected} replaces {reference} because the exact item did not pass every hard gate.",
                $"由於原功法未通過所有硬性條件，以{selected}替代{reference}。"),
            CompleteLoadoutDeviationKind.Omission => new(
                $"{reference} is omitted because no feasible verified placement was found.",
                $"未找到可行且已驗證的配置，因此省略{reference}。"),
            CompleteLoadoutDeviationKind.SelectedExtra => new(
                $"{selected} is added for its verified role or contribution.",
                $"加入{selected}以提供已驗證的角色或貢獻。"),
            CompleteLoadoutDeviationKind.UnresolvedEvidence => new(
                $"{reference} cannot be selected until the missing or conflicting evidence is resolved.",
                $"必須先解決缺少或衝突的證據，才能選用{reference}。"),
            _ => new(
                "The selected budget or universal allocation differs from the reference.",
                "所選類別容量或萬用格分配與參考配置不同。")
        };
    }

    private static CompleteLoadoutDeviationViewModel MapDeviation(
        CompleteLoadoutDeviationResponse deviation,
        IReadOnlyDictionary<int, string> skillNames) => new(
            deviation.Kind,
            deviation.Category,
            deviation.ReferenceSkillId,
            deviation.SelectedSkillId,
            SkillExplanation(
                deviation.Kind,
                deviation.ReferenceSkillId,
                deviation.SelectedSkillId,
                skillNames),
            deviation.Kind == CompleteLoadoutDeviationKind.UnresolvedEvidence
                ? new BilingualText(
                    "Confirm the affected save or current-screen evidence, then calculate again.",
                    "請確認受影響的存檔或目前畫面證據，再重新計算。")
                : new BilingualText(
                    "This difference belongs to the authoritative selected result.",
                    "此差異屬於目前的權威所選結果。"));

    private static CompleteLoadoutManualStepViewModel MapManualStep(
        CompleteLoadoutManualStepResponse step,
        IReadOnlyDictionary<int, string> skillNames)
    {
        var skill = step.SkillId.HasValue
            ? SkillName(step.SkillId.Value, skillNames)
            : null;
        var directionEnglish = step.RequiredDirection.HasValue
            ? step.RequiredDirection == PracticeDirection.Reverse
                ? "Reverse"
                : step.RequiredDirection == PracticeDirection.Direct
                    ? "Direct"
                    : "Neutral"
            : null;
        var directionChinese = step.RequiredDirection.HasValue
            ? step.RequiredDirection == PracticeDirection.Reverse
                ? "逆練"
                : step.RequiredDirection == PracticeDirection.Direct
                    ? "正練"
                    : "中性"
            : null;
        return new CompleteLoadoutManualStepViewModel(
            step.SkillId,
            skill is null
                ? new BilingualText(
                    "Complete the verified manual preparation step.",
                    "完成已驗證的手動準備步驟。")
                : new BilingualText(
                    $"Complete the verified {directionEnglish} breakthrough/pages for {skill}.",
                    $"完成{skill}已驗證的{directionChinese}突破／書頁。"),
            new BilingualText(
                "Information only: make this change manually in the game, then calculate again before relying on its effects.",
                "僅供參考：請在遊戲中手動變更，然後重新計算，才可依賴其效果。"));
    }

    private static CompleteLoadoutSearchViewModel MapCompleteSearch(
        CompleteLoadoutResponse result) => new(
            result.SearchCompleteness.State,
            result.SearchCompleteness.IsExhaustive,
            result.SearchCoverage.ReferenceItemCount,
            result.SearchCoverage.CandidateUniverseCount,
            result.SearchCoverage.ExploredCombinationCount,
            result.SearchCoverage.FeasibleCandidateCount,
            result.SearchCoverage.RetainedCandidateCount,
            result.SearchCoverage.Terminations,
            result.SearchCompleteness.State switch
            {
                CompleteLoadoutSearchCompletenessState.Exhaustive => new(
                    "The complete search finished within all configured limits.",
                    "完整搜尋已在所有設定限制內完成。"),
                CompleteLoadoutSearchCompletenessState.Bounded when
                    result.SelectionMode == CompleteLoadoutSelectionMode
                        .NoFeasibleCompleteLoadout => new(
                    "No feasible complete loadout was found within the stated bounds. Increase the affected bound and calculate again to search further.",
                    "在所述限制內未找到可行的完整配置；請提高受影響的限制並重新計算，以繼續搜尋。"),
                CompleteLoadoutSearchCompletenessState.Bounded => new(
                    "This is the closest result found within the stated bounds. Increase the affected bound and calculate again to search further.",
                    "這是在所述限制內找到的最接近結果；請提高受影響的限制並重新計算，以繼續搜尋。"),
                CompleteLoadoutSearchCompletenessState.Cancelled => new(
                    "The complete search was cancelled; calculate again for a replacement result.",
                    "完整搜尋已取消；請重新計算以取得替代結果。"),
                _ => new("Search state unavailable.", "無法取得搜尋狀態。")
            });

    private static CompleteLoadoutEvidenceGapViewModel MapEvidenceGap(
        CompleteLoadoutFeasibilityFactResponse fact,
        IReadOnlyDictionary<int, string> skillNames)
    {
        var skill = fact.ReferenceSkillId.HasValue
            ? SkillName(fact.ReferenceSkillId.Value, skillNames)
            : null;
        var subjectEnglish = skill ?? "The affected reference requirement";
        var subjectChinese = skill ?? "受影響的參考需求";
        return new CompleteLoadoutEvidenceGapViewModel(
            fact.Status,
            fact.Category,
            fact.ReferenceSkillId,
            fact.Status switch
            {
                CompleteLoadoutFeasibilityStatus.Unsatisfied => new(
                    $"{subjectEnglish} does not satisfy a verified hard requirement.",
                    $"{subjectChinese}不符合一項已驗證的硬性需求。"),
                CompleteLoadoutFeasibilityStatus.Unknown => new(
                    $"{subjectEnglish} needs evidence that is not currently available.",
                    $"{subjectChinese}所需的證據目前無法取得。"),
                CompleteLoadoutFeasibilityStatus.Unsupported => new(
                    $"{subjectEnglish} is not supported by the current verified rule set.",
                    $"目前已驗證規則集不支援{subjectChinese}。"),
                CompleteLoadoutFeasibilityStatus.Conflicting => new(
                    $"{subjectEnglish} has conflicting evidence.",
                    $"{subjectChinese}的證據互相衝突。"),
                _ => new(
                    $"{subjectEnglish} is satisfied.",
                    $"{subjectChinese}已符合。")
            },
            fact.Status == CompleteLoadoutFeasibilityStatus.Unsatisfied
                ? new BilingualText(
                    "Change the affected skill or preparation, then calculate again.",
                    "請調整受影響的功法或準備，再重新計算。")
                : new BilingualText(
                    "Confirm the affected save or current-screen evidence, then calculate again.",
                    "請確認受影響的存檔或目前畫面證據，再重新計算。"));
    }

    private static string SkillName(
        int skillId,
        IReadOnlyDictionary<int, string> skillNames) =>
        skillNames.GetValueOrDefault(skillId, $"#{skillId}");

    private static TacticalSelectedLoadoutViewModel? MapSelectedLoadout(
        TacticalSelectedLoadoutResponse? selected,
        IReadOnlyDictionary<int, string> skillNames)
    {
        if (selected is null)
        {
            return null;
        }

        var categories = selected.Categories.Select(category =>
            new TacticalLoadoutCategoryViewModel(
                category.Category,
                category.SlotBudget.Used
                    ?? throw new ArgumentException(
                        "A selected feasible loadout requires known slot use."),
                category.SlotBudget.Capacity,
                category.Category == SkillCategory.Neigong
                    ? 0
                    : category.Category switch
                    {
                        SkillCategory.Attack => selected.UniversalSlots.Attack,
                        SkillCategory.Agility => selected.UniversalSlots.Agility,
                        SkillCategory.Defense => selected.UniversalSlots.Defense,
                        SkillCategory.Assistance =>
                            selected.UniversalSlots.Assistance,
                        _ => 0
                    })).ToArray();
        var universal = new GenericSlotAllocation(
            selected.UniversalSlots.TotalAvailable,
            selected.UniversalSlots.Attack,
            selected.UniversalSlots.Agility,
            selected.UniversalSlots.Defense,
            selected.UniversalSlots.Assistance);
        return new TacticalSelectedLoadoutViewModel(
            selected.Fingerprint,
            selected.TotalScore,
            categories,
            universal,
            selected.Skills.Select(MapSkill).ToArray(),
            selected.OptionalAlternatives.Select(MapSkill).ToArray(),
            selected.Changes.Select(change =>
                new TacticalLoadoutChangeViewModel(
                    change.Kind,
                    ChangeText(change, skillNames))).ToArray());

        TacticalLoadoutSkillViewModel MapSkill(
            TacticalLoadoutSkillResponse skill) => new(
            skill.SkillId,
            skillNames.GetValueOrDefault(
                skill.SkillId,
                $"Skill {skill.SkillId}"),
            skill.Category,
            skill.Direction,
            skill.EffectiveCost,
            skill.Assignment,
            skill.RecoveryCastCount,
            skill.IsScoringEligible,
            new BilingualText(
                $"Verified limitation: {skill.LimitationIdentity}.",
                $"已驗證限制：{skill.LimitationIdentity}。"));
    }

    private static BilingualText ChangeText(
        TacticalPreparationCheckResponse change,
        IReadOnlyDictionary<int, string> skillNames)
    {
        var skill = change.SkillId.HasValue
            ? skillNames.GetValueOrDefault(
                change.SkillId.Value,
                $"Skill {change.SkillId.Value}")
            : null;
        var detail = change.ReferenceIdentity is null
            ? change.ManualActionIdentity
            : $"{change.ManualActionIdentity} [{change.ReferenceIdentity}]";
        return change.Kind switch
        {
            TacticalPreparationCheckKind.RemoveSkill => new(
                $"Remove {skill} manually.",
                $"手動移除{skill}。"),
            TacticalPreparationCheckKind.AddSkill => new(
                $"Add {skill} manually.",
                $"手動加入{skill}。"),
            TacticalPreparationCheckKind.ChangeDirection => new(
                $"Change {skill} to {change.Direction} practice manually.",
                $"手動把{skill}改為{(change.Direction == PracticeDirection.Reverse ? "逆練" : "正練")}。"),
            TacticalPreparationCheckKind.CompleteBreakthrough => new(
                $"Complete the required {change.Direction} breakthrough/pages for {skill} before adding it.",
                $"加入{skill}前，先完成所需的{(change.Direction == PracticeDirection.Reverse ? "逆練" : "正練")}突破／書頁。"),
            TacticalPreparationCheckKind.LegendaryCostAssignment => new(
                $"Assign the exact legendary slot to {skill}: {detail}.",
                $"把指定奇書格分配給{skill}：{detail}。"),
            _ => new(
                $"Confirm manually: {detail}.",
                $"手動確認：{detail}。")
        };
    }

    private static TacticalStageViewModel MapStage(
        TacticalPlanStageResponse stage,
        IReadOnlyDictionary<string, TacticalRulePurpose> transitionPurposes,
        IReadOnlyDictionary<int, string> skillNames) => new(
            stage.Stage,
            stage.State,
            StageLimitation(stage),
            stage.Steps.Select(step => MapStep(
                stage.Stage,
                step,
                transitionPurposes,
                skillNames)).ToArray());

    private static TacticalStepViewModel MapStep(
        TacticalPlanStage stage,
        TacticalPlanStepResponse step,
        IReadOnlyDictionary<string, TacticalRulePurpose> transitionPurposes,
        IReadOnlyDictionary<int, string> skillNames)
    {
        var state = ConditionState(step);
        var purpose = step.Transitions
            .Select(identity => transitionPurposes.TryGetValue(
                identity,
                out var value)
                    ? value
                    : (TacticalRulePurpose?)null)
            .FirstOrDefault(value => value.HasValue);
        return new TacticalStepViewModel(
            step.Order,
            step.BranchKind,
            state,
            ConditionText(stage, state),
            ActionText(stage, step, skillNames),
            PurposeText(purpose),
            StepLimitation(state),
            step.Requirements.Select(MapRequirement).ToArray(),
            step.Evidence
                .DistinctBy(item => (
                    item.Source,
                    item.GameDataVersion,
                    item.RuleVersion,
                    item.ScopeIdentity))
                .Select(MapEvidence)
                .ToArray());
    }

    private static TacticalConditionPresentationState ConditionState(
        TacticalPlanStepResponse step)
    {
        var outcomes = step.Requirements.Select(item => item.Outcome).ToArray();
        if (outcomes.Contains(TacticalRequirementOutcome.Conflicting))
        {
            return TacticalConditionPresentationState.Conflicting;
        }

        if (outcomes.Contains(TacticalRequirementOutcome.Unsupported))
        {
            return TacticalConditionPresentationState.Unsupported;
        }

        if (outcomes.Contains(TacticalRequirementOutcome.Unsatisfied))
        {
            return TacticalConditionPresentationState.Unsatisfied;
        }

        if (outcomes.Contains(TacticalRequirementOutcome.Unknown))
        {
            return TacticalConditionPresentationState.NeedsConfirmation;
        }

        return step.BranchKind == TacticalStepBranchKind.Fallback
            ? TacticalConditionPresentationState.Fallback
            : TacticalConditionPresentationState.Confirmed;
    }

    private static BilingualText ConditionText(
        TacticalPlanStage stage,
        TacticalConditionPresentationState state)
    {
        if (state == TacticalConditionPresentationState.Conflicting)
        {
            return new(
                "Confirm the conflicting target or player state before acting.",
                "操作前，請先確認互相衝突的目標或玩家狀態。");
        }

        if (state is TacticalConditionPresentationState.NeedsConfirmation
            or TacticalConditionPresentationState.Unresolved)
        {
            return new(
                "Confirm the listed target or player state before acting.",
                "操作前，請先確認列出的目標或玩家狀態。");
        }

        return stage switch
        {
            TacticalPlanStage.Preparation => new(
                "Before combat, confirm this preparation requirement.",
                "戰鬥前，請確認此準備需求。"),
            TacticalPlanStage.Opening => new(
                "At combat opening, use this only when its requirements are present.",
                "戰鬥開場時，只有在需求成立時才使用。"),
            TacticalPlanStage.TargetStateResponse => new(
                "When the listed target state is observed, use the manual response.",
                "觀察到列出的目標狀態時，請手動應對。"),
            TacticalPlanStage.Recovery => new(
                "After the verified execution cost, confirm the recovery condition.",
                "出現已驗證的執行代價後，請確認恢復條件。"),
            TacticalPlanStage.Finish => new(
                "Only when the supported finish window is confirmed.",
                "只有在確認受支援的收尾時機時才操作。"),
            TacticalPlanStage.Fallback => new(
                "If the primary condition fails or remains unresolved.",
                "主要條件不成立或仍未解決時。"),
            _ => new("Confirm the typed condition.", "請確認此條件。")
        };
    }

    private static BilingualText ActionText(
        TacticalPlanStage stage,
        TacticalPlanStepResponse step,
        IReadOnlyDictionary<int, string> skillNames)
    {
        var name = step.SkillId.HasValue && skillNames.TryGetValue(
            step.SkillId.Value,
            out var value)
                ? value
                : null;
        if (name is not null)
        {
            return stage == TacticalPlanStage.Preparation
                ? new(
                    $"Prepare {name} manually as specified by the selected loadout.",
                    $"依所選運功方案手動準備{name}。")
                : new(
                    $"Use {name} manually when the listed condition is present.",
                    $"列出的條件成立時，請手動使用{name}。");
        }

        return new(
            "Carry out the typed manual action only when the listed condition is present.",
            "只有在列出的條件成立時，才執行此手動操作。");
    }

    private static BilingualText PurposeText(TacticalRulePurpose? purpose) =>
        purpose switch
        {
            TacticalRulePurpose.DirectMagicMindPressure => new(
                "Recognize the verified direct-practice mind-pressure transition.",
                "辨識已驗證的正練失神壓力轉換。"),
            TacticalRulePurpose.DistractionMarkAccumulation => new(
                "Address verified distraction-mark accumulation.",
                "應對已驗證的失神標記累積。"),
            TacticalRulePurpose.MindResonanceCountdown => new(
                "Address the verified mind-resonance countdown.",
                "應對已驗證的心神共鳴倒數。"),
            TacticalRulePurpose.MindResonanceCascade => new(
                "Address the verified mind-resonance cascade.",
                "應對已驗證的心神共鳴連鎖。"),
            TacticalRulePurpose.DefeatMarkReset => new(
                "Account for the verified defeat-mark reset.",
                "納入已驗證的戰敗標記清除。"),
            TacticalRulePurpose.CastSuppression => new(
                "Suppress the verified direct-practice cast window.",
                "壓制已驗證的正練施展時機。"),
            TacticalRulePurpose.DirectPracticeSelfLock => new(
                "Account for the verified direct-practice self-lock.",
                "納入已驗證的正練自我封鎖。"),
            TacticalRulePurpose.DirectPracticeLockRecovery => new(
                "Recover from the verified direct-practice lock.",
                "從已驗證的正練封鎖中恢復。"),
            TacticalRulePurpose.MarkDurationReduction => new(
                "Reduce the verified mark duration.",
                "縮短已驗證的標記持續時間。"),
            TacticalRulePurpose.ResonanceDurationReduction => new(
                "Reduce the verified resonance duration.",
                "縮短已驗證的共鳴持續時間。"),
            TacticalRulePurpose.HindranceMarkRemoval => new(
                "Remove hindrance marks under the verified condition.",
                "在已驗證條件下移除妨害標記。"),
            TacticalRulePurpose.EnemyAttackPowerReduction => new(
                "Reduce enemy attack power under the verified condition.",
                "在已驗證條件下降低敵方摧破威力。"),
            TacticalRulePurpose.ResetResourcePressure => new(
                "Apply the verified reset-resource pressure route.",
                "使用已驗證的清除資源壓力路徑。"),
            TacticalRulePurpose.ConditionalMarkTransfer => new(
                "Use the verified conditional mark-transfer route.",
                "使用已驗證的條件式標記轉移路徑。"),
            TacticalRulePurpose.DamageChannelChoice => new(
                "Use the evidence-backed attack channel.",
                "使用有證據支持的攻擊管道。"),
            TacticalRulePurpose.FinishWindowSupport => new(
                "Use the separately verified finish window.",
                "使用另行驗證的收尾時機。"),
            _ => new(
                "Obtain the verified purpose represented by this plan step.",
                "取得此計畫步驟所代表的已驗證用途。")
        };

    private static BilingualText StageLimitation(
        TacticalPlanStageResponse stage) => stage.State switch
        {
            TacticalPlanStageState.Unsupported when
                stage.Stage == TacticalPlanStage.Finish => new(
                    "Finish evidence unavailable; no finish action is inferred.",
                    "缺少收尾證據；不推測任何收尾操作。"),
            TacticalPlanStageState.Unsupported => new(
                "This stage is unsupported by the current verified evidence.",
                "目前已驗證證據不支援此階段。"),
            TacticalPlanStageState.Omitted => new(
                "No separate action is required for this stage.",
                "此階段不需要獨立操作。"),
            _ => new(
                "Follow only the listed conditions and manual actions.",
                "只依照列出的條件及手動操作執行。")
        };

    private static BilingualText StepLimitation(
        TacticalConditionPresentationState state) => state switch
        {
            TacticalConditionPresentationState.Confirmed => new(
                "This purpose is limited to the listed verified condition.",
                "此用途只限列出的已驗證條件。"),
            TacticalConditionPresentationState.Conflicting => new(
                "Conflicting evidence prevents treating this condition as satisfied.",
                "證據互相衝突，因此不能視為已符合條件。"),
            TacticalConditionPresentationState.Unsupported => new(
                "The current evidence does not support this condition.",
                "目前證據不支援此條件。"),
            TacticalConditionPresentationState.Unsatisfied => new(
                "The required condition is not satisfied.",
                "所需條件尚未符合。"),
            TacticalConditionPresentationState.Fallback => new(
                "Use only as the separately supported fallback branch.",
                "只能作為另行支援的後備分支使用。"),
            _ => new(
                "Confirm this condition manually; no default value is assumed.",
                "請手動確認此條件；系統不會假定預設值。")
        };

    private static TacticalRequirementViewModel MapRequirement(
        TacticalRequirementEvaluationResponse requirement) => new(
            requirement.Outcome,
            requirement.Outcome switch
            {
                TacticalRequirementOutcome.Satisfied => new(
                    "The typed prerequisite is satisfied for this result.",
                    "此結果已符合該項型別化前置需求。"),
                TacticalRequirementOutcome.Unsatisfied => new(
                    "The typed prerequisite is not satisfied.",
                    "尚未符合該項型別化前置需求。"),
                TacticalRequirementOutcome.Unknown => new(
                    "The prerequisite must be confirmed manually.",
                    "必須手動確認該項前置需求。"),
                TacticalRequirementOutcome.Unsupported => new(
                    "The current verified rules do not support this prerequisite.",
                    "目前已驗證規則不支援該項前置需求。"),
                TacticalRequirementOutcome.Conflicting => new(
                    "The prerequisite has conflicting evidence.",
                    "該項前置需求的證據互相衝突。"),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(requirement),
                    requirement.Outcome,
                    "Unknown tactical requirement outcome.")
            });

    private static IReadOnlyList<TacticalGapViewModel> MapGaps(
        TacticalCombatResponse response)
    {
        var gaps = new List<TacticalGapViewModel>();
        if (response.TargetChain is not null)
        {
            foreach (var transition in response.TargetChain.Transitions
                .Where(item => item.Applicability !=
                    TacticalRuleApplicability.Applicable))
            {
                gaps.Add(new TacticalGapViewModel(
                    transition.Applicability switch
                    {
                        TacticalRuleApplicability.Conflicting =>
                            TacticalConditionPresentationState.Conflicting,
                        TacticalRuleApplicability.Contrary =>
                            TacticalConditionPresentationState.Unsatisfied,
                        _ => TacticalConditionPresentationState
                            .NeedsConfirmation
                    },
                    PurposeText(transition.Purpose),
                    new BilingualText(
                        "This transition and every dependent plan branch remain inactive or conditional.",
                        "此轉換及所有依賴它的計畫分支仍未啟用或屬條件式。")));
            }
        }

        if (response.ExecutionContext is not null)
        {
            foreach (var fact in response.ExecutionContext.Current
                .Concat(response.ExecutionContext.Proposed)
                .Where(item => item.State != TacticalContextFactState.Available)
                .DistinctBy(item => item.State)
                .Take(3))
            {
                gaps.Add(new TacticalGapViewModel(
                    fact.State switch
                    {
                        TacticalContextFactState.Conflicting =>
                            TacticalConditionPresentationState.Conflicting,
                        TacticalContextFactState.Unsupported =>
                            TacticalConditionPresentationState.Unsupported,
                        _ => TacticalConditionPresentationState
                            .NeedsConfirmation
                    },
                    new BilingualText(
                        "A required execution-context value is not confirmed.",
                        "一項必要的執行情境值尚未確認。"),
                    new BilingualText(
                        "Affected candidates and steps remain unresolved instead of using a default.",
                        "受影響的候選方案及步驟維持未解決，不會使用預設值。")));
            }
        }

        return gaps.Take(8).ToArray();
    }

    private static TacticalSearchSummaryViewModel MapSearch(
        TacticalSearchResponse search)
    {
        var coverage = search.Coverage;
        var bound = coverage.FirstTerminator switch
        {
            TacticalSearchTerminator.OptionLimit =>
                coverage.Bounds.MaximumOptions,
            TacticalSearchTerminator.ExplorationLimit =>
                coverage.Bounds.MaximumExploredCombinations,
            TacticalSearchTerminator.TimeLimit =>
                coverage.Bounds.MaximumElapsedMilliseconds,
            TacticalSearchTerminator.ResultLimit =>
                coverage.Bounds.MaximumResults,
            _ => 0
        };
        return new TacticalSearchSummaryViewModel(
            search.IsComplete,
            coverage.CandidateUniverseCount,
            coverage.AdmittedCount,
            coverage.RejectedCount,
            coverage.UnsupportedCount,
            coverage.IrrelevantCount,
            coverage.DominatedCount,
            coverage.ExploredCombinationCount,
            coverage.FeasibleResultCount,
            coverage.RetainedResultCount,
            coverage.FirstTerminator,
            bound);
    }

    private static TacticalScoreComponentViewModel MapScore(
        TacticalScoreComponentResponse component) => new(
            component.Kind,
            component.State,
            component.BaseWeight,
            component.AppliedWeight,
            component.NormalizedValue,
            component.Contribution,
            ScoreMeaning(component.Kind),
            component.State == TacticalScoreComponentState.Available
                ? new BilingualText(
                    "Contribution applies only to this verified result.",
                    "此貢獻只適用於本次已驗證結果。")
                : new BilingualText(
                    "Evidence is unavailable, so this component is excluded rather than treated as zero.",
                    "證據無法取得，因此此項會被排除，而非視為零。"));

    private static BilingualText ScoreMeaning(
        TacticalScoreComponentKind kind) => kind switch
        {
            TacticalScoreComponentKind.CausalValue => new(
                "Supported marginal contribution to the applicable target chain.",
                "對適用目標因果鏈的受支援邊際貢獻。"),
            TacticalScoreComponentKind.LayeredProtection => new(
                "Separately verified protection or fallback interaction.",
                "另行驗證的保護或後備互動。"),
            TacticalScoreComponentKind.TimingOpportunity => new(
                "Whether the verified timing window can be recognized.",
                "能否辨識已驗證的時機窗口。"),
            TacticalScoreComponentKind.ExecutionReliability => new(
                "Known preparation, resources, and execution requirements.",
                "已知的準備、資源及執行需求。"),
            TacticalScoreComponentKind.RecoveryCost => new(
                "Verified self-lock, resource, and recovery consequences.",
                "已驗證的自我封鎖、資源及恢復後果。"),
            TacticalScoreComponentKind.FinishPath => new(
                "Separately supported attack route and finish condition.",
                "另行支援的攻擊路徑及收尾條件。"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

    private static IReadOnlyList<TacticalCandidateGroupViewModel> MapCandidates(
        TacticalCombatResponse response,
        IReadOnlyDictionary<int, string> skillNames)
    {
        if (response.CandidateDiscovery is null)
        {
            return [];
        }

        var selected = response.SelectedLoadout?.SelectedCandidates
            .ToHashSet(StringComparer.Ordinal)
            ?? new HashSet<string>(StringComparer.Ordinal);
        var decisions = response.Search?.CandidateDecisions.ToDictionary(
            item => item.Identity,
            StringComparer.Ordinal)
            ?? new Dictionary<string, TacticalSearchCandidateResponse>(
                StringComparer.Ordinal);
        return response.CandidateDiscovery.Candidates
            .Select(candidate =>
            {
                decisions.TryGetValue(candidate.Identity, out var decision);
                var group = selected.Contains(candidate.Identity)
                    ? TacticalCandidatePresentationGroup.Selected
                    : MapCandidateGroup(decision?.Decision
                        ?? candidate.Decision);
                return (group, candidate: new TacticalCandidateViewModel(
                    skillNames.TryGetValue(candidate.SkillId, out var name)
                        ? name
                        : "Unnamed skill",
                    candidate.Category,
                    candidate.Direction,
                    candidate.RequiresBreakthrough,
                    CandidateReason(group)));
            })
            .GroupBy(item => item.group)
            .OrderBy(group => group.Key)
            .Select(group => new TacticalCandidateGroupViewModel(
                group.Key,
                group.Select(item => item.candidate).ToArray()))
            .ToArray();
    }

    private static TacticalCandidatePresentationGroup MapCandidateGroup(
        TacticalCandidateDecision decision) => decision switch
        {
            TacticalCandidateDecision.Admitted =>
                TacticalCandidatePresentationGroup.AdmittedAlternative,
            TacticalCandidateDecision.Rejected =>
                TacticalCandidatePresentationGroup.Rejected,
            TacticalCandidateDecision.Unsupported =>
                TacticalCandidatePresentationGroup.Unsupported,
            TacticalCandidateDecision.Irrelevant =>
                TacticalCandidatePresentationGroup.Irrelevant,
            TacticalCandidateDecision.Dominated =>
                TacticalCandidatePresentationGroup.Dominated,
            _ => throw new ArgumentOutOfRangeException(nameof(decision), decision, null)
        };

    private static BilingualText CandidateReason(
        TacticalCandidatePresentationGroup group) => group switch
        {
            TacticalCandidatePresentationGroup.Selected => new(
                "Selected in the displayed feasible loadout.",
                "已選入目前顯示的可行運功方案。"),
            TacticalCandidatePresentationGroup.AdmittedAlternative => new(
                "Passed the known hard gates but was not selected.",
                "已通過已知硬性條件，但未被選取。"),
            TacticalCandidatePresentationGroup.Rejected => new(
                "A hard feasibility requirement failed.",
                "未通過一項硬性可行性需求。"),
            TacticalCandidatePresentationGroup.Unsupported => new(
                "No verified tactical role or effect supports this option.",
                "沒有已驗證的戰術角色或效果支援此選項。"),
            TacticalCandidatePresentationGroup.Irrelevant => new(
                "A proof shows no contribution to the selected target chain.",
                "證明顯示此選項不會貢獻於所選目標因果鏈。"),
            TacticalCandidatePresentationGroup.Dominated => new(
                "A documented option is strictly preferable in this exact context.",
                "在此精確情境中，另一個有記錄的選項嚴格更合適。"),
            _ => throw new ArgumentOutOfRangeException(nameof(group), group, null)
        };

    private static IEnumerable<TacticalEvidenceResponse> CollectEvidence(
        TacticalCombatResponse response)
    {
        if (response.TargetChain is not null)
        {
            foreach (var value in response.TargetChain.Transitions
                .SelectMany(item => item.Evidence)
                .Concat(response.TargetChain.Roles.SelectMany(item =>
                    item.Evidence)))
            {
                yield return value;
            }
        }

        if (response.Plan is not null)
        {
            foreach (var value in response.Plan.SharedEvidence
                .Concat(response.Plan.Stages.SelectMany(stage =>
                    stage.Evidence))
                .Concat(response.Plan.Stages.SelectMany(stage =>
                    stage.Steps).SelectMany(step => step.Evidence)))
            {
                yield return value;
            }
        }
    }

    private static TacticalEvidenceSummaryViewModel MapEvidence(
        TacticalEvidenceResponse evidence) => new(
            evidence.Source,
            evidence.GameDataVersion,
            evidence.RuleVersion,
            evidence.ScopeIdentity.Contains("EXACT", StringComparison.Ordinal)
                ? new BilingualText(
                    "Exact-target scope",
                    "精確目標範圍")
                : new BilingualText(
                    "Broad verified-rule scope",
                    "廣泛的已驗證規則範圍"));

}
