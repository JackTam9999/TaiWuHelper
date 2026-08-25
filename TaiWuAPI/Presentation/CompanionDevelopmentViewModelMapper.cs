using System.Globalization;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Application.Localization;
using TaiWuAPI.Contracts.CompanionDevelopment;
using TaiWuAPI.Localization;

namespace TaiWuAPI.Presentation;

public static class CompanionDevelopmentViewModelMapper
{
    public static IReadOnlyList<CompanionDevelopmentCandidateOptionViewModel>
        MapCandidates(CompanionFinderViewModel finder) =>
        [.. finder.Candidates.Select(candidate => new
            CompanionDevelopmentCandidateOptionViewModel(
                candidate.CharacterId,
                candidate.DisplayName,
                string.Join(" · ", new[]
                {
                    candidate.LocationName,
                    candidate.CurrentAgeLabel
                }.Where(value => !string.IsNullOrWhiteSpace(value)))))];

    public static CompanionDevelopmentResultViewModel Map(
        CompanionDevelopmentPlanningResult result,
        TaiwuLanguage language,
        string candidateName,
        string disciplineName)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Plan is null)
        {
            throw new ArgumentException(
                "An authoritative development plan is required.",
                nameof(result));
        }

        var response = CompanionDevelopmentResponseMapper.Map(
            result,
            ApiLanguage(language));
        var evidence = response.Evidence.ToDictionary(
            item => item.Reference,
            StringComparer.Ordinal);
        var limitations = response.Limitations.ToDictionary(
            item => item.Identity,
            StringComparer.Ordinal);
        var opportunities = response.Opportunities.ToDictionary(
            item => item.Reference,
            StringComparer.Ordinal);
        return new CompanionDevelopmentResultViewModel(
            response.Status,
            response.Readiness!.Outcome,
            StableDisplay(candidateName),
            StableDisplay(disciplineName),
            $"{T(language, CompanionDevelopmentUiTextKey.MartialBaseObjective)} · {StableDisplay(disciplineName)}",
            OutcomeLabel(response.Readiness.Outcome, language),
            response.Readiness.Explanation,
            T(language, response.Baseline!.SnapshotStatus
                    == CompanionDevelopmentApiSnapshotStatus.Partial
                ? CompanionDevelopmentUiTextKey.PartialSnapshot
                : CompanionDevelopmentUiTextKey.CurrentSnapshot),
            response.Baseline.SnapshotStatus
                == CompanionDevelopmentApiSnapshotStatus.Partial,
            response.Readiness.HasVerifiedPlan,
            [.. response.Gaps.Select(item => MapGap(
                item,
                evidence,
                limitations,
                language))],
            [.. response.Phases.Select(item => MapPhase(
                item,
                opportunities,
                limitations,
                language))],
            [.. response.Opportunities.Select(item => MapOpportunity(
                item,
                language))],
            [.. response.Alternatives.Select(item => MapAlternative(
                item,
                opportunities,
                language))],
            [.. response.Conflicts.Select(item => MapConflict(
                item,
                limitations,
                language))],
            [.. response.Evidence.Select(item => Evidence(item, language))
                .Distinct(StringComparer.Ordinal)],
            [.. response.Limitations.Select(item =>
                Limitation(item.Kind, language)).Distinct(StringComparer.Ordinal)],
            MapBounds(response, language),
            [.. response.Diagnostics.Select(item => Diagnostic(
                item.Identity,
                language))]);
    }

    public static CompanionDevelopmentNoticeViewModel MapFailure(
        CompanionDevelopmentPlanningStatus status,
        TaiwuLanguage language) => status switch
        {
            CompanionDevelopmentPlanningStatus.InvalidRequest => Notice(
                language,
                CompanionDevelopmentUiTextKey.InvalidTitle,
                CompanionDevelopmentUiTextKey.InvalidMessage,
                false),
            CompanionDevelopmentPlanningStatus.CandidateNotFound => Notice(
                language,
                CompanionDevelopmentUiTextKey.CandidateMissingTitle,
                CompanionDevelopmentUiTextKey.CandidateMissingMessage,
                true),
            CompanionDevelopmentPlanningStatus.SaveUnavailable => Notice(
                language,
                CompanionDevelopmentUiTextKey.SaveUnavailableTitle,
                CompanionDevelopmentUiTextKey.SaveUnavailableMessage,
                true),
            CompanionDevelopmentPlanningStatus.ChangedRevision => Notice(
                language,
                CompanionDevelopmentUiTextKey.ChangedRevisionTitle,
                CompanionDevelopmentUiTextKey.ChangedRevisionMessage,
                true),
            CompanionDevelopmentPlanningStatus.UnsupportedObjective
                or CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion
                or CompanionDevelopmentPlanningStatus.StaleRegistry
                or CompanionDevelopmentPlanningStatus.ProfileLimitExceeded =>
                    Notice(
                        language,
                        CompanionDevelopmentUiTextKey.UnsupportedTitle,
                        CompanionDevelopmentUiTextKey.UnsupportedMessage,
                        false),
            CompanionDevelopmentPlanningStatus.Cancelled => Notice(
                language,
                CompanionDevelopmentUiTextKey.CancelledTitle,
                CompanionDevelopmentUiTextKey.CancelledMessage,
                true),
            _ => Notice(
                language,
                CompanionDevelopmentUiTextKey.SourceFailureTitle,
                CompanionDevelopmentUiTextKey.SourceFailureMessage,
                true)
        };

    private static CompanionDevelopmentGapViewModel MapGap(
        CompanionDevelopmentApiGapResponse gap,
        IReadOnlyDictionary<string, CompanionDevelopmentApiEvidenceResponse>
            evidence,
        IReadOnlyDictionary<string, CompanionDevelopmentApiLimitationResponse>
            limitations,
        TaiwuLanguage language) => new(
        T(language, CompanionDevelopmentUiTextKey.MartialBaseObjective),
        Value(gap.CurrentValue, language),
        CurrentState(gap.CurrentState, language),
        Value(gap.TargetValue, language),
        gap.NumericGap.HasValue
            ? $"{gap.NumericGap.Value.ToString(CultureInfo.InvariantCulture)} {T(language, CompanionDevelopmentUiTextKey.QualificationPoints)}"
            : gap.GapState == CompanionDevelopmentApiGapState.Satisfied
                ? language == TaiwuLanguage.Chinese ? "無差距" : "No gap"
                : T(language, CompanionDevelopmentUiTextKey.Unavailable),
        GapState(gap.GapState, language),
        gap.Explanation,
        [.. gap.EvidenceReferences
            .Where(evidence.ContainsKey)
            .Select(reference => Evidence(evidence[reference], language))
            .Distinct(StringComparer.Ordinal)],
        [.. gap.LimitationIdentities
            .Where(limitations.ContainsKey)
            .Select(identity => Limitation(limitations[identity].Kind, language))
            .Distinct(StringComparer.Ordinal)]);

    private static CompanionDevelopmentPhaseViewModel MapPhase(
        CompanionDevelopmentApiPhaseResponse phase,
        IReadOnlyDictionary<string, CompanionDevelopmentApiOpportunityResponse>
            opportunities,
        IReadOnlyDictionary<string, CompanionDevelopmentApiLimitationResponse>
            limitations,
        TaiwuLanguage language) => new(
        phase.Ordinal,
        language == TaiwuLanguage.Chinese
            ? $"第 {phase.Ordinal.ToString(CultureInfo.InvariantCulture)} 階段"
            : $"Phase {phase.Ordinal.ToString(CultureInfo.InvariantCulture)}",
        phase.Ordinal == 1,
        phase.IsCurrentlyExecutable,
        [.. phase.EntryPrerequisites.Select(item =>
            Requirement(item.Kind, language))],
        [.. phase.Steps.Select(item => MapStep(
            item,
            opportunities,
            limitations,
            language))],
        Checkpoint(phase.RereadCheckpoint.Kind, language));

    private static CompanionDevelopmentStepViewModel MapStep(
        CompanionDevelopmentApiStepResponse step,
        IReadOnlyDictionary<string, CompanionDevelopmentApiOpportunityResponse>
            opportunities,
        IReadOnlyDictionary<string, CompanionDevelopmentApiLimitationResponse>
            limitations,
        TaiwuLanguage language)
    {
        opportunities.TryGetValue(step.OpportunityReference, out var opportunity);
        return new CompanionDevelopmentStepViewModel(
            language == TaiwuLanguage.Chinese ? "手動檢查步驟" : "Manual review step",
            opportunity is null
                ? T(language, CompanionDevelopmentUiTextKey.ManualReview)
                : Opportunity(opportunity.Kind, language),
            opportunity is null
                ? T(language, CompanionDevelopmentUiTextKey.Unavailable)
                : Contribution(opportunity.Contribution, language),
            T(language, CompanionDevelopmentUiTextKey.MartialBaseObjective),
            [.. step.HardRequirements.Select(item =>
                $"{Requirement(item.Kind, language)} · {Gate(item.State, language)}")],
            Checkpoint(step.ExpectedCheckpoint.Kind, language),
            limitations.TryGetValue(step.LimitationIdentity, out var limitation)
                ? Limitation(limitation.Kind, language)
                : T(language, CompanionDevelopmentUiTextKey.ReviewEvidence));
    }

    private static CompanionDevelopmentOpportunityViewModel MapOpportunity(
        CompanionDevelopmentApiOpportunityResponse opportunity,
        TaiwuLanguage language) => new(
        Opportunity(opportunity.Kind, language),
        Contribution(opportunity.Contribution, language),
        Gate(opportunity.EvaluationState, language),
        [.. opportunity.Gates.Select(item =>
            $"{Requirement(item.Kind, language)} · {Gate(item.State, language)}")]);

    private static CompanionDevelopmentAlternativeViewModel MapAlternative(
        CompanionDevelopmentApiAlternativeResponse alternative,
        IReadOnlyDictionary<string, CompanionDevelopmentApiOpportunityResponse>
            opportunities,
        TaiwuLanguage language) => new(
        language == TaiwuLanguage.Chinese ? "替代培養路徑" : "Alternative development path",
        opportunities.TryGetValue(
            alternative.OpportunityReference,
            out var opportunity)
            ? Opportunity(opportunity.Kind, language)
            : T(language, CompanionDevelopmentUiTextKey.ManualReview),
        T(language, CompanionDevelopmentUiTextKey.MartialBaseObjective),
        T(language, CompanionDevelopmentUiTextKey.ReviewEvidence));

    private static CompanionDevelopmentConflictViewModel MapConflict(
        CompanionDevelopmentApiConflictResponse conflict,
        IReadOnlyDictionary<string, CompanionDevelopmentApiLimitationResponse>
            limitations,
        TaiwuLanguage language) => new(
        language == TaiwuLanguage.Chinese ? "培養目標衝突" : "Development objective conflict",
        language == TaiwuLanguage.Chinese
            ? "兩個目標對同一能力提出不相容的要求；不會合併為通用分數。"
            : "Two objectives place incompatible requirements on the same capability; they are not merged into a universal score.",
        [.. conflict.LimitationIdentities
            .Where(limitations.ContainsKey)
            .Select(identity => Limitation(limitations[identity].Kind, language))]);

    private static CompanionDevelopmentBoundsViewModel MapBounds(
        CompanionDevelopmentApiResponse response,
        TaiwuLanguage language)
    {
        var bounds = response.Bounds!;
        var coverage = response.Coverage!;
        return new CompanionDevelopmentBoundsViewModel(
            Number(bounds.MaximumOpportunityEvaluations),
            Number(bounds.MaximumPhases),
            Number(bounds.MaximumSteps),
            Number(bounds.MaximumExploredCombinations),
            Number(bounds.MaximumRetainedAlternatives),
            $"{Number(bounds.MaximumElapsedMilliseconds)} ms",
            language == TaiwuLanguage.Chinese
                ? $"檢查 {Number(coverage.ExaminedOpportunityCount)}；評估 {Number(coverage.EvaluatedOpportunityCount)}；保留 {Number(coverage.PhaseCount)} 個階段與 {Number(coverage.RetainedAlternativeCount)} 個替代方案。"
                : $"Examined {Number(coverage.ExaminedOpportunityCount)}; evaluated {Number(coverage.EvaluatedOpportunityCount)}; retained {Number(coverage.PhaseCount)} phases and {Number(coverage.RetainedAlternativeCount)} alternatives.",
            T(language, coverage.Terminator switch
            {
                CompanionDevelopmentApiTerminator.Completed =>
                    CompanionDevelopmentUiTextKey.BoundCompleted,
                CompanionDevelopmentApiTerminator.BoundReached =>
                    CompanionDevelopmentUiTextKey.BoundReached,
                _ => CompanionDevelopmentUiTextKey.BoundCancelled
            }));
    }

    private static string Evidence(
        CompanionDevelopmentApiEvidenceResponse evidence,
        TaiwuLanguage language) =>
        $"{T(language, evidence.SourceKind switch
        {
            CompanionDevelopmentApiEvidenceSourceKind.ConfiguredSave => CompanionDevelopmentUiTextKey.SourceConfiguredSave,
            CompanionDevelopmentApiEvidenceSourceKind.InstalledGameData => CompanionDevelopmentUiTextKey.SourceInstalledData,
            CompanionDevelopmentApiEvidenceSourceKind.HelperRule => CompanionDevelopmentUiTextKey.SourceHelperRule,
            CompanionDevelopmentApiEvidenceSourceKind.EvidenceReport => CompanionDevelopmentUiTextKey.SourceReport,
            _ => CompanionDevelopmentUiTextKey.SourceObservation
        })} · {T(language, CompanionDevelopmentUiTextKey.Version)} {evidence.SourceVersion}";

    private static string Limitation(
        CompanionDevelopmentApiLimitationKind kind,
        TaiwuLanguage language) => kind switch
        {
            CompanionDevelopmentApiLimitationKind.ReachabilityUnknown =>
                language == TaiwuLanguage.Chinese
                    ? "目前證據不證明此目標可達。"
                    : "Current evidence does not prove that this target is reachable.",
            CompanionDevelopmentApiLimitationKind.OpportunityUnavailable =>
                language == TaiwuLanguage.Chinese ? "沒有可用的已驗證機會。" : "No verified opportunity is available.",
            CompanionDevelopmentApiLimitationKind.LiveModifierUnavailable =>
                language == TaiwuLanguage.Chinese ? "未讀取即時修正值。" : "Live modifiers were not read.",
            CompanionDevelopmentApiLimitationKind.SourceVersionUnsupported
                or CompanionDevelopmentApiLimitationKind.RegistryVersionUnsupported
                or CompanionDevelopmentApiLimitationKind.OpportunityUnsupported =>
                    T(language, CompanionDevelopmentUiTextKey.UnsupportedMessage),
            CompanionDevelopmentApiLimitationKind.CurrentEvidenceUnavailable =>
                language == TaiwuLanguage.Chinese ? "缺少目前能力證據。" : "Current capability evidence is unavailable.",
            CompanionDevelopmentApiLimitationKind.CurrentEvidenceStale =>
                language == TaiwuLanguage.Chinese ? "目前能力證據已過期。" : "Current capability evidence is stale.",
            CompanionDevelopmentApiLimitationKind.CurrentEvidenceConflicting =>
                language == TaiwuLanguage.Chinese ? "目前能力證據互相衝突。" : "Current capability evidence conflicts.",
            CompanionDevelopmentApiLimitationKind.NonComparableTarget =>
                language == TaiwuLanguage.Chinese ? "目前值與目標無法比較。" : "The current value and target are not comparable.",
            CompanionDevelopmentApiLimitationKind.RequirementUnsatisfied =>
                language == TaiwuLanguage.Chinese ? "先決條件未符合。" : "A prerequisite is not satisfied.",
            CompanionDevelopmentApiLimitationKind.RequirementUnknown
                or CompanionDevelopmentApiLimitationKind.ManualConfirmationRequired =>
                    language == TaiwuLanguage.Chinese ? "先決條件需要手動確認。" : "A prerequisite needs manual confirmation.",
            CompanionDevelopmentApiLimitationKind.RequirementConflicting =>
                language == TaiwuLanguage.Chinese ? "先決條件證據互相衝突。" : "Prerequisite evidence conflicts.",
            CompanionDevelopmentApiLimitationKind.RequirementUnsupported =>
                language == TaiwuLanguage.Chinese ? "不支援此先決條件。" : "A prerequisite is unsupported.",
            CompanionDevelopmentApiLimitationKind.FuturePrerequisite =>
                T(language, CompanionDevelopmentUiTextKey.RequirementFuture),
            CompanionDevelopmentApiLimitationKind.CandidateBoundReached
                or CompanionDevelopmentApiLimitationKind.PlanBounded =>
                    T(language, CompanionDevelopmentUiTextKey.BoundedTitle),
            CompanionDevelopmentApiLimitationKind.PlanCancelled =>
                T(language, CompanionDevelopmentUiTextKey.CancelledMessage),
            CompanionDevelopmentApiLimitationKind.PlanBlocked =>
                T(language, CompanionDevelopmentUiTextKey.BlockedTitle),
            _ => language == TaiwuLanguage.Chinese
                ? "目前證據沒有可用的已驗證規劃。"
                : "Current evidence has no verified plan available."
        };

    private static string CurrentState(
        CompanionDevelopmentApiCurrentEvidenceState state,
        TaiwuLanguage language) => state switch
        {
            CompanionDevelopmentApiCurrentEvidenceState.Missing =>
                language == TaiwuLanguage.Chinese ? "缺少證據" : "Evidence missing",
            CompanionDevelopmentApiCurrentEvidenceState.Confirmed =>
                language == TaiwuLanguage.Chinese ? "已確認" : "Confirmed",
            CompanionDevelopmentApiCurrentEvidenceState.Incomplete =>
                language == TaiwuLanguage.Chinese ? "證據不完整" : "Evidence incomplete",
            CompanionDevelopmentApiCurrentEvidenceState.Unsupported =>
                T(language, CompanionDevelopmentUiTextKey.RequirementUnsupported),
            CompanionDevelopmentApiCurrentEvidenceState.Stale =>
                language == TaiwuLanguage.Chinese ? "證據已過期" : "Evidence stale",
            CompanionDevelopmentApiCurrentEvidenceState.Conflicting =>
                language == TaiwuLanguage.Chinese ? "證據衝突" : "Evidence conflicting",
            _ => language == TaiwuLanguage.Chinese ? "非數值證據" : "Non-numeric evidence"
        };

    private static string GapState(
        CompanionDevelopmentApiGapState state,
        TaiwuLanguage language) => state switch
        {
            CompanionDevelopmentApiGapState.Satisfied =>
                language == TaiwuLanguage.Chinese ? "已符合目標" : "Target satisfied",
            CompanionDevelopmentApiGapState.PositiveGap =>
                language == TaiwuLanguage.Chinese ? "存在已確認差距" : "Confirmed positive gap",
            CompanionDevelopmentApiGapState.CurrentUnavailable =>
                language == TaiwuLanguage.Chinese ? "目前值無法取得" : "Current value unavailable",
            CompanionDevelopmentApiGapState.CurrentStale =>
                language == TaiwuLanguage.Chinese ? "目前值已過期" : "Current value stale",
            CompanionDevelopmentApiGapState.CurrentConflicting =>
                language == TaiwuLanguage.Chinese ? "目前值互相衝突" : "Current value conflicting",
            CompanionDevelopmentApiGapState.UnsupportedTarget =>
                T(language, CompanionDevelopmentUiTextKey.UnsupportedTitle),
            _ => language == TaiwuLanguage.Chinese ? "無法比較" : "Not comparable"
        };

    private static string OutcomeLabel(
        CompanionDevelopmentApiPlanOutcome outcome,
        TaiwuLanguage language) => (language, outcome) switch
        {
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.AlreadySatisfied) => "目前能力已符合目標",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.GapReported) => "已確認培養差距",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.PlanAvailable) => "已有已驗證規劃",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.ManualConfirmationRequired) => "需要手動確認",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.EvidenceIncomplete) => "證據不完整",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.Blocked) => "規劃受阻",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.Stale) => "證據已過期",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.Unsupported) => "不支援此規劃",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.Conflict) => "目標互相衝突",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiPlanOutcome.Bounded) => "已達到規劃界限",
            (TaiwuLanguage.Chinese, _) => "規劃已取消",
            (_, CompanionDevelopmentApiPlanOutcome.AlreadySatisfied) => "Current capability satisfies the target",
            (_, CompanionDevelopmentApiPlanOutcome.GapReported) => "Development gap confirmed",
            (_, CompanionDevelopmentApiPlanOutcome.PlanAvailable) => "Verified plan available",
            (_, CompanionDevelopmentApiPlanOutcome.ManualConfirmationRequired) => "Manual confirmation required",
            (_, CompanionDevelopmentApiPlanOutcome.EvidenceIncomplete) => "Evidence incomplete",
            (_, CompanionDevelopmentApiPlanOutcome.Blocked) => "Planning blocked",
            (_, CompanionDevelopmentApiPlanOutcome.Stale) => "Evidence stale",
            (_, CompanionDevelopmentApiPlanOutcome.Unsupported) => "Plan unsupported",
            (_, CompanionDevelopmentApiPlanOutcome.Conflict) => "Objectives conflict",
            (_, CompanionDevelopmentApiPlanOutcome.Bounded) => "Planning bound reached",
            _ => "Planning cancelled"
        };

    private static string Requirement(
        CompanionDevelopmentApiRequirementKind kind,
        TaiwuLanguage language) => kind switch
        {
            CompanionDevelopmentApiRequirementKind.SupportedSourceVersion => language == TaiwuLanguage.Chinese ? "來源版本受支援" : "Supported source version",
            CompanionDevelopmentApiRequirementKind.ApprovedCandidateSource => language == TaiwuLanguage.Chinese ? "核准同伴來源" : "Approved companion source",
            CompanionDevelopmentApiRequirementKind.CurrentFactAvailable => language == TaiwuLanguage.Chinese ? "目前能力證據可用" : "Current capability evidence available",
            CompanionDevelopmentApiRequirementKind.Ownership => language == TaiwuLanguage.Chinese ? "持有條件" : "Ownership requirement",
            CompanionDevelopmentApiRequirementKind.Eligibility => language == TaiwuLanguage.Chinese ? "資格條件" : "Eligibility requirement",
            CompanionDevelopmentApiRequirementKind.Access => language == TaiwuLanguage.Chinese ? "存取條件" : "Access requirement",
            CompanionDevelopmentApiRequirementKind.Relationship => language == TaiwuLanguage.Chinese ? "關係條件" : "Relationship requirement",
            CompanionDevelopmentApiRequirementKind.BookOrPage => language == TaiwuLanguage.Chinese ? "書頁條件" : "Book or page requirement",
            CompanionDevelopmentApiRequirementKind.Resource => language == TaiwuLanguage.Chinese ? "資源條件" : "Resource requirement",
            CompanionDevelopmentApiRequirementKind.Equipment => language == TaiwuLanguage.Chinese ? "裝備證據條件" : "Equipment evidence requirement",
            CompanionDevelopmentApiRequirementKind.Qualification => language == TaiwuLanguage.Chinese ? "資質條件" : "Qualification requirement",
            CompanionDevelopmentApiRequirementKind.CurrentState => language == TaiwuLanguage.Chinese ? "目前狀態條件" : "Current-state requirement",
            CompanionDevelopmentApiRequirementKind.ManualConfirmation => language == TaiwuLanguage.Chinese ? "手動確認" : "Manual confirmation",
            CompanionDevelopmentApiRequirementKind.FuturePrerequisite => T(language, CompanionDevelopmentUiTextKey.RequirementFuture),
            _ => T(language, CompanionDevelopmentUiTextKey.RequirementUnsupported)
        };

    private static string Gate(
        CompanionDevelopmentApiGateState state,
        TaiwuLanguage language) => T(language, state switch
        {
            CompanionDevelopmentApiGateState.Satisfied => CompanionDevelopmentUiTextKey.RequirementSatisfied,
            CompanionDevelopmentApiGateState.Unsatisfied => CompanionDevelopmentUiTextKey.RequirementUnsatisfied,
            CompanionDevelopmentApiGateState.Unknown => CompanionDevelopmentUiTextKey.RequirementUnknown,
            CompanionDevelopmentApiGateState.Conflicting => CompanionDevelopmentUiTextKey.RequirementConflicting,
            CompanionDevelopmentApiGateState.Unsupported => CompanionDevelopmentUiTextKey.RequirementUnsupported,
            _ => CompanionDevelopmentUiTextKey.RequirementFuture
        });

    private static string Opportunity(
        CompanionDevelopmentApiOpportunityKind kind,
        TaiwuLanguage language) => (language, kind) switch
        {
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.Training) => "培養證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.Study) => "研讀證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.Equipment) => "裝備相關證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.Teaching) => "傳授相關證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.VillageRoleLearning) => "村務學習證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.BuildingBookTeaching) => "建築書頁證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.FeatureChange) => "特性變更證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.Transfer) => "轉移證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiOpportunityKind.Inheritance) => "傳承證據",
            (TaiwuLanguage.Chinese, _) => "其他培養證據",
            (_, CompanionDevelopmentApiOpportunityKind.Training) => "Training evidence",
            (_, CompanionDevelopmentApiOpportunityKind.Study) => "Study evidence",
            (_, CompanionDevelopmentApiOpportunityKind.Equipment) => "Equipment-related evidence",
            (_, CompanionDevelopmentApiOpportunityKind.Teaching) => "Teaching-related evidence",
            (_, CompanionDevelopmentApiOpportunityKind.VillageRoleLearning) => "Village-role learning evidence",
            (_, CompanionDevelopmentApiOpportunityKind.BuildingBookTeaching) => "Building book evidence",
            (_, CompanionDevelopmentApiOpportunityKind.FeatureChange) => "Feature-change evidence",
            (_, CompanionDevelopmentApiOpportunityKind.Transfer) => "Transfer evidence",
            (_, CompanionDevelopmentApiOpportunityKind.Inheritance) => "Inheritance evidence",
            _ => "Other development evidence"
        };

    private static string Contribution(
        CompanionDevelopmentApiContributionResponse contribution,
        TaiwuLanguage language) => contribution.NumericValue.HasValue
        ? $"+{Number(contribution.NumericValue.Value)} {T(language, CompanionDevelopmentUiTextKey.QualificationPoints)}"
        : language == TaiwuLanguage.Chinese ? "已驗證的類別變更" : "Verified categorical change";

    private static string Checkpoint(
        CompanionDevelopmentApiCheckpointKind kind,
        TaiwuLanguage language) => (language, kind) switch
        {
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiCheckpointKind.ManualConfirmation) => "手動確認後重新檢查證據",
            (TaiwuLanguage.Chinese, CompanionDevelopmentApiCheckpointKind.FreshSnapshot) => "重新讀取一份新的不可變快照",
            (TaiwuLanguage.Chinese, _) => "完成階段後重新讀取",
            (_, CompanionDevelopmentApiCheckpointKind.ManualConfirmation) => "Review the evidence again after manual confirmation",
            (_, CompanionDevelopmentApiCheckpointKind.FreshSnapshot) => "Read a fresh immutable snapshot",
            _ => "Reread after phase completion"
        };

    private static string Diagnostic(string identity, TaiwuLanguage language) =>
        identity switch
        {
            "DEVELOPMENT_SNAPSHOT_PARTIAL" => T(language, CompanionDevelopmentUiTextKey.PartialSnapshot),
            "DEVELOPMENT_OPPORTUNITY_REGISTRY_EMPTY" => T(language, CompanionDevelopmentUiTextKey.NoOpportunities),
            "DEVELOPMENT_GAP_DOES_NOT_PROVE_REACHABILITY" => T(language, CompanionDevelopmentUiTextKey.NoVerifiedPhasesMessage),
            _ => T(language, CompanionDevelopmentUiTextKey.ReviewEvidence)
        };

    private static string Value(short? value, TaiwuLanguage language) =>
        value.HasValue
            ? $"{Number(value.Value)} {T(language, CompanionDevelopmentUiTextKey.QualificationPoints)}"
            : T(language, CompanionDevelopmentUiTextKey.Unavailable);

    private static string StableDisplay(string value) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A localized display value is required.")
            : value.Trim();

    private static string Number(int value) =>
        value.ToString("N0", CultureInfo.InvariantCulture);

    private static CompanionDevelopmentNoticeViewModel Notice(
        TaiwuLanguage language,
        CompanionDevelopmentUiTextKey title,
        CompanionDevelopmentUiTextKey message,
        bool canRetry) => new(
        T(language, title),
        T(language, message),
        canRetry);

    private static CompanionDevelopmentApiLanguage ApiLanguage(
        TaiwuLanguage language) => language switch
        {
            TaiwuLanguage.English => CompanionDevelopmentApiLanguage.English,
            TaiwuLanguage.Chinese =>
                CompanionDevelopmentApiLanguage.TraditionalChinese,
            _ => throw new ArgumentOutOfRangeException(
                nameof(language), language, "Unknown UI language.")
        };

    private static string T(
        TaiwuLanguage language,
        CompanionDevelopmentUiTextKey key) =>
        CompanionDevelopmentUiText.Get(language, key);
}
