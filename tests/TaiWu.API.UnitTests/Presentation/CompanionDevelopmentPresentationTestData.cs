using NSubstitute;
using TaiWu.Application.CompanionCandidates;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Application.Localization;
using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using TaiWuAPI.Contracts.CompanionDevelopment;
using TaiWuAPI.Presentation;
using Xunit;

namespace TaiWu.API.UnitTests.Presentation;

internal static class CompanionDevelopmentPresentationTestData
{
    internal const string Sha =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    internal static CompanionDevelopmentPlanningResult Result(
        CandidateProfileFact? fact = null,
        short target = 50) => ResultCore(fact ?? Confirmed(40), target);

    internal static CompanionDevelopmentPlanningResult MissingResult(
        short target = 50) => ResultCore(fact: null, target);

    private static CompanionDevelopmentPlanningResult ResultCore(
        CandidateProfileFact? fact,
        short target)
    {
        var request = CompanionDevelopmentPlanningRequest.CurrentGapOnly(
            new CandidateIdentity(9),
            Martial(0),
            target);
        return new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                request,
                SnapshotRead(fact),
                TestContext.Current.CancellationToken);
    }

    internal static CandidateProfileFact Confirmed(short value)
    {
        var provenance = new CandidateFactProvenance(
            CandidateEvidenceSourceKind.ConfiguredSave,
            "CONFIGURED_SAVE",
            "1",
            Sha);
        return CandidateProfileFact.Confirmed(
            Capability(),
            CandidateFactValue.Int16(value),
            provenance,
            [new CandidateEvidenceReference("CURRENT_FACT", provenance)]);
    }

    internal static CandidateProfileFact Incomplete() =>
        CandidateProfileFact.Incomplete(
            Capability(),
            new CandidateUnavailableReason(
                "CURRENT_INCOMPLETE",
                "Synthetic incomplete fact."),
            []);

    internal static CompanionDevelopmentResultViewModel FullModel(
        TaiwuLanguage language)
    {
        var chinese = language == TaiwuLanguage.Chinese;
        var capability = chinese ? "存檔基礎武學資質目標" :
            "Saved base martial aptitude target";
        var prerequisite = chinese ? "手動確認 · 需要確認" :
            "Manual confirmation · Needs confirmation";
        var step = new CompanionDevelopmentStepViewModel(
            chinese ? "手動檢查步驟" : "Manual review step",
            chinese ? "研讀證據" : "Study evidence",
            chinese ? "+5 存檔基礎資質點數" :
                "+5 saved-base aptitude points",
            capability,
            [prerequisite],
            chinese ? "重新讀取一份新的不可變快照" :
                "Read a fresh immutable snapshot",
            chinese ? "目前證據不證明此目標可達。" :
                "Current evidence does not prove that this target is reachable.");
        return new CompanionDevelopmentResultViewModel(
            CompanionDevelopmentApiStatus.EvidenceIncomplete,
            CompanionDevelopmentApiPlanOutcome.ManualConfirmationRequired,
            chinese ? "林青" : "Lin Qing",
            chinese ? "範例武學類別" : "Example martial discipline",
            $"{capability} · {(chinese ? "範例武學類別" : "Example martial discipline")}",
            chinese ? "需要手動確認" : "Manual confirmation required",
            chinese ? "繼續前需要手動確認。" :
                "Manual confirmation is required before continuing.",
            chinese ? "部分不可變快照" : "Partial immutable snapshot",
            IsPartial: true,
            HasVerifiedPlan: true,
            [new CompanionDevelopmentGapViewModel(
                capability,
                chinese ? "40 存檔基礎資質點數" :
                    "40 saved-base aptitude points",
                chinese ? "已確認" : "Confirmed",
                chinese ? "50 存檔基礎資質點數" :
                    "50 saved-base aptitude points",
                chinese ? "10 存檔基礎資質點數" :
                    "10 saved-base aptitude points",
                chinese ? "存在已確認差距" : "Confirmed positive gap",
                chinese ? "已確認能力差距；現有證據不足以證明可達路徑。" :
                    "The capability gap is confirmed; available evidence does not prove a reachable path.",
                [chinese ? "設定存檔證據 · 版本 1" :
                    "Configured save evidence · version 1"],
                [chinese ? "目前證據不證明此目標可達。" :
                    "Current evidence does not prove that this target is reachable."])],
            [
                new CompanionDevelopmentPhaseViewModel(
                    1,
                    chinese ? "第 1 階段" : "Phase 1",
                    IsNext: true,
                    IsCurrentlyExecutable: true,
                    [prerequisite],
                    [step],
                    chinese ? "手動確認後重新檢查證據" :
                        "Review the evidence again after manual confirmation"),
                new CompanionDevelopmentPhaseViewModel(
                    2,
                    chinese ? "第 2 階段" : "Phase 2",
                    IsNext: false,
                    IsCurrentlyExecutable: false,
                    [chinese ? "未來先決條件" : "Future prerequisite"],
                    [step],
                    chinese ? "重新讀取一份新的不可變快照" :
                        "Read a fresh immutable snapshot")
            ],
            [new CompanionDevelopmentOpportunityViewModel(
                chinese ? "研讀證據" : "Study evidence",
                chinese ? "+5 存檔基礎資質點數" :
                    "+5 saved-base aptitude points",
                chinese ? "需要確認" : "Needs confirmation",
                [prerequisite])],
            [new CompanionDevelopmentAlternativeViewModel(
                chinese ? "替代培養路徑" : "Alternative development path",
                chinese ? "研讀證據" : "Study evidence",
                capability,
                chinese ? "在遊戲內作任何決定前，請檢查具名證據與限制。" :
                    "Review the named evidence and limitations before making any in-game decision.")],
            [new CompanionDevelopmentConflictViewModel(
                chinese ? "培養目標衝突" : "Development objective conflict",
                chinese ? "兩個目標不會合併為通用分數。" :
                    "Two objectives are not merged into a universal score.",
                [chinese ? "先決條件證據互相衝突。" :
                    "Prerequisite evidence conflicts."])],
            [chinese ? "設定存檔證據 · 版本 1" :
                "Configured save evidence · version 1"],
            [chinese ? "目前證據不證明此目標可達。" :
                "Current evidence does not prove that this target is reachable."],
            new CompanionDevelopmentBoundsViewModel(
                "8", "2", "4", "16", "3", "2,000 ms",
                chinese ? "檢查 2；評估 1；保留 2 個階段與 1 個替代方案。" :
                    "Examined 2; evaluated 1; retained 2 phases and 1 alternatives.",
                chinese ? "在要求界限內完成" :
                    "Completed within the requested bounds"),
            [chinese ? "需要手動檢查" : "Manual review required"]);
    }

    private static CompanionDevelopmentSnapshotReadResult SnapshotRead(
        CandidateProfileFact? fact)
    {
        var versions = new CandidateProfileSourceVersions(
            Sha,
            VerifiedCompanionDevelopmentObjectives.SupportedGameDataVersion,
            VerifiedCompanionDevelopmentObjectives.ProfileMappingVersion,
            VerifiedCompanionDevelopmentObjectives.DisciplineCatalogVersion,
            VerifiedCompanionDevelopmentObjectives.FingerprintSchemaVersion);
        var profile = new CandidateProfile(
            new CandidateIdentity(9),
            CandidateUniverseState.Eligible,
            versions,
            fact is null ? [] : [fact],
            []);
        var snapshot = new CompanionCandidateSnapshot(
            DateTimeOffset.Parse("2026-08-25T10:00:00Z"),
            versions,
            [profile],
            omissions: [],
            warnings: [],
            diagnostics: [],
            displays: []);
        return new BuildCompanionDevelopmentSnapshot().Execute(
            CompanionCandidateSnapshotReadResult.Complete(snapshot),
            new CompanionDevelopmentSnapshotRequest(profile.Identity),
            TestContext.Current.CancellationToken);
    }

    private static CandidateProfileFieldIdentity Capability() => new(
        CandidateProfileField.BaseMartialQualification,
        Martial(0));

    private static CandidateDisciplineIdentity Martial(short type) => new(
        CandidateDisciplineDomain.Martial,
        type);
}
