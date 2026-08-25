using TaiWuAPI.Contracts.CompanionDevelopment;

namespace TaiWuAPI.Localization;

internal static class CompanionDevelopmentApiText
{
    public static string Failure(
        CompanionDevelopmentApiLanguage language,
        string identity) => language switch
        {
            CompanionDevelopmentApiLanguage.TraditionalChinese => identity switch
            {
                "COMPANION_DEVELOPMENT_REQUEST_INVALID" =>
                    "同伴培養規劃要求無效。",
                "DEVELOPMENT_PLANNING_CANCELLED" => "同伴培養規劃已取消。",
                "DEVELOPMENT_OBJECTIVE_UNSUPPORTED" => "不支援指定的培養目標。",
                "COMPARISON_DEVELOPMENT_OBJECTIVE_UNSUPPORTED" =>
                    "不支援指定的比較培養目標。",
                "DEVELOPMENT_OBJECTIVE_SOURCE_VERSION_UNSUPPORTED" =>
                    "目前資料版本不支援指定的培養目標。",
                "COMPARISON_OBJECTIVE_SOURCE_VERSION_UNSUPPORTED" =>
                    "目前資料版本不支援指定的比較培養目標。",
                "DEVELOPMENT_OPPORTUNITY_REGISTRY_STALE" =>
                    "培養機會目錄版本已過期。",
                "CANDIDATE_SOURCE_RULE_UNSUPPORTED" =>
                    "不支援指定的同伴資料來源規則。",
                "DEVELOPMENT_SNAPSHOT_UNAVAILABLE" => "無法讀取同伴培養快照。",
                _ => "無法產生同伴培養規劃。"
            },
            _ => identity switch
            {
                "COMPANION_DEVELOPMENT_REQUEST_INVALID" =>
                    "The companion-development planning request is invalid.",
                "DEVELOPMENT_PLANNING_CANCELLED" =>
                    "Companion-development planning was cancelled.",
                "DEVELOPMENT_OBJECTIVE_UNSUPPORTED" =>
                    "The requested development objective is unsupported.",
                "COMPARISON_DEVELOPMENT_OBJECTIVE_UNSUPPORTED" =>
                    "The requested comparison objective is unsupported.",
                "DEVELOPMENT_OBJECTIVE_SOURCE_VERSION_UNSUPPORTED" =>
                    "The current source version does not support this objective.",
                "COMPARISON_OBJECTIVE_SOURCE_VERSION_UNSUPPORTED" =>
                    "The current source version does not support the comparison objective.",
                "DEVELOPMENT_OPPORTUNITY_REGISTRY_STALE" =>
                    "The development-opportunity registry version is stale.",
                "CANDIDATE_SOURCE_RULE_UNSUPPORTED" =>
                    "The requested companion source rule is unsupported.",
                "DEVELOPMENT_SNAPSHOT_UNAVAILABLE" =>
                    "The companion-development snapshot is unavailable.",
                _ => "Companion-development planning could not be completed."
            }
        };

    public static string Outcome(
        CompanionDevelopmentApiLanguage language,
        CompanionDevelopmentApiPlanOutcome outcome) => language switch
        {
            CompanionDevelopmentApiLanguage.TraditionalChinese => outcome switch
            {
                CompanionDevelopmentApiPlanOutcome.AlreadySatisfied =>
                    "目前能力已符合目標。",
                CompanionDevelopmentApiPlanOutcome.GapReported =>
                    "已確認能力差距；現有證據不足以證明可達路徑。",
                CompanionDevelopmentApiPlanOutcome.PlanAvailable =>
                    "已找到經驗證的培養規劃。",
                CompanionDevelopmentApiPlanOutcome.ManualConfirmationRequired =>
                    "繼續前需要手動確認。",
                CompanionDevelopmentApiPlanOutcome.EvidenceIncomplete =>
                    "證據不完整。",
                CompanionDevelopmentApiPlanOutcome.Blocked => "培養規劃受阻。",
                CompanionDevelopmentApiPlanOutcome.Stale => "培養證據已過期。",
                CompanionDevelopmentApiPlanOutcome.Unsupported =>
                    "目前資料不支援此規劃。",
                CompanionDevelopmentApiPlanOutcome.Conflict => "目標互相衝突。",
                CompanionDevelopmentApiPlanOutcome.Bounded =>
                    "規劃已達到要求的界限。",
                _ => "培養規劃已取消。"
            },
            _ => outcome switch
            {
                CompanionDevelopmentApiPlanOutcome.AlreadySatisfied =>
                    "The current capability already satisfies the objective.",
                CompanionDevelopmentApiPlanOutcome.GapReported =>
                    "The capability gap is confirmed; available evidence does not prove a reachable path.",
                CompanionDevelopmentApiPlanOutcome.PlanAvailable =>
                    "A verified development plan is available.",
                CompanionDevelopmentApiPlanOutcome.ManualConfirmationRequired =>
                    "Manual confirmation is required before continuing.",
                CompanionDevelopmentApiPlanOutcome.EvidenceIncomplete =>
                    "The planning evidence is incomplete.",
                CompanionDevelopmentApiPlanOutcome.Blocked =>
                    "Development planning is blocked.",
                CompanionDevelopmentApiPlanOutcome.Stale =>
                    "The development evidence is stale.",
                CompanionDevelopmentApiPlanOutcome.Unsupported =>
                    "The plan is unsupported by the current evidence.",
                CompanionDevelopmentApiPlanOutcome.Conflict =>
                    "The objectives conflict.",
                CompanionDevelopmentApiPlanOutcome.Bounded =>
                    "Planning reached a requested bound.",
                _ => "Development planning was cancelled."
            }
        };

    public static string Gap(
        CompanionDevelopmentApiLanguage language,
        CompanionDevelopmentApiGapState state) => language switch
        {
            CompanionDevelopmentApiLanguage.TraditionalChinese => state switch
            {
                CompanionDevelopmentApiGapState.Satisfied => "已符合",
                CompanionDevelopmentApiGapState.PositiveGap => "存在差距",
                CompanionDevelopmentApiGapState.CurrentUnavailable => "缺少目前值",
                CompanionDevelopmentApiGapState.CurrentStale => "目前值已過期",
                CompanionDevelopmentApiGapState.CurrentConflicting => "目前值互相衝突",
                CompanionDevelopmentApiGapState.UnsupportedTarget => "不支援的目標",
                _ => "無法比較"
            },
            _ => state switch
            {
                CompanionDevelopmentApiGapState.Satisfied => "Satisfied",
                CompanionDevelopmentApiGapState.PositiveGap => "Positive gap",
                CompanionDevelopmentApiGapState.CurrentUnavailable =>
                    "Current value unavailable",
                CompanionDevelopmentApiGapState.CurrentStale =>
                    "Current value stale",
                CompanionDevelopmentApiGapState.CurrentConflicting =>
                    "Current value conflicting",
                CompanionDevelopmentApiGapState.UnsupportedTarget =>
                    "Unsupported target",
                _ => "Not comparable"
            }
        };

    public static string IdentityMessage(
        CompanionDevelopmentApiLanguage language,
        string identity) => language ==
            CompanionDevelopmentApiLanguage.TraditionalChinese
        ? $"規劃證據：{identity}"
        : $"Planning evidence: {identity}";
}
