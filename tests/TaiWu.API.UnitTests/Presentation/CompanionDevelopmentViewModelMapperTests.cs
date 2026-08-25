using TaiWu.Application.CompanionDevelopment;
using TaiWu.Application.Localization;
using TaiWuAPI.Contracts.CompanionDevelopment;
using TaiWuAPI.Presentation;
using Xunit;

namespace TaiWu.API.UnitTests.Presentation;

public sealed class CompanionDevelopmentViewModelMapperTests
{
    [Fact]
    public void Gap_mapper_uses_names_and_safe_evidence_instead_of_raw_keys()
    {
        var model = CompanionDevelopmentViewModelMapper.Map(
            CompanionDevelopmentPresentationTestData.Result(),
            TaiwuLanguage.English,
            "Lin Qing",
            "Example martial discipline");

        Assert.Equal("Lin Qing", model.CandidateName);
        Assert.Equal("Example martial discipline", model.DisciplineName);
        Assert.Equal(
            CompanionDevelopmentApiPlanOutcome.GapReported,
            model.Outcome);
        var gap = Assert.Single(model.Gaps);
        Assert.Equal("40 saved-base aptitude points", gap.CurrentLabel);
        Assert.Equal("50 saved-base aptitude points", gap.TargetLabel);
        Assert.Equal("10 saved-base aptitude points", gap.GapLabel);
        Assert.Equal("Confirmed", gap.CurrentStateLabel);
        Assert.Contains(
            model.Evidence,
            item => item.StartsWith(
                "Evidence report · version",
                StringComparison.Ordinal));
        Assert.DoesNotContain(
            model.Evidence.Concat(model.Limitations),
            item => item.Contains("CURRENT_FACT", StringComparison.Ordinal)
                || item.Contains("REACHABILITY", StringComparison.Ordinal)
                || item.Contains(CompanionDevelopmentPresentationTestData.Sha,
                    StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_and_confirmed_zero_remain_different_presented_states()
    {
        var missing = CompanionDevelopmentViewModelMapper.Map(
            CompanionDevelopmentPresentationTestData.MissingResult(),
            TaiwuLanguage.English,
            "Lin Qing",
            "Example martial discipline");
        var zero = CompanionDevelopmentViewModelMapper.Map(
            CompanionDevelopmentPresentationTestData.Result(
                CompanionDevelopmentPresentationTestData.Confirmed(0)),
            TaiwuLanguage.English,
            "Lin Qing",
            "Example martial discipline");

        Assert.Equal("Unavailable", Assert.Single(missing.Gaps).CurrentLabel);
        Assert.Equal(
            "Evidence missing",
            Assert.Single(missing.Gaps).CurrentStateLabel);
        Assert.Equal(
            "0 saved-base aptitude points",
            Assert.Single(zero.Gaps).CurrentLabel);
        Assert.Equal("Confirmed", Assert.Single(zero.Gaps).CurrentStateLabel);
    }

    [Fact]
    public void Chinese_mapping_preserves_facts_order_and_states()
    {
        var result = CompanionDevelopmentPresentationTestData.Result();
        var english = CompanionDevelopmentViewModelMapper.Map(
            result,
            TaiwuLanguage.English,
            "Lin Qing",
            "Example martial discipline");
        var chinese = CompanionDevelopmentViewModelMapper.Map(
            result,
            TaiwuLanguage.Chinese,
            "林青",
            "範例武學類別");

        Assert.Equal(english.Status, chinese.Status);
        Assert.Equal(english.Outcome, chinese.Outcome);
        Assert.Equal(english.Gaps.Count, chinese.Gaps.Count);
        Assert.Equal(
            english.Gaps.Select(item => item.CurrentLabel.Split(' ')[0]),
            chinese.Gaps.Select(item => item.CurrentLabel.Split(' ')[0]));
        Assert.Equal(
            english.Gaps.Select(item => item.TargetLabel.Split(' ')[0]),
            chinese.Gaps.Select(item => item.TargetLabel.Split(' ')[0]));
        Assert.NotEqual(english.OutcomeLabel, chinese.OutcomeLabel);
        Assert.NotEqual(
            Assert.Single(english.Gaps).GapStateLabel,
            Assert.Single(chinese.Gaps).GapStateLabel);
    }

    [Theory]
    [InlineData(CompanionDevelopmentPlanningStatus.InvalidRequest, false)]
    [InlineData(CompanionDevelopmentPlanningStatus.CandidateNotFound, true)]
    [InlineData(CompanionDevelopmentPlanningStatus.SaveUnavailable, true)]
    [InlineData(CompanionDevelopmentPlanningStatus.UnsupportedObjective, false)]
    [InlineData(CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion, false)]
    [InlineData(CompanionDevelopmentPlanningStatus.StaleRegistry, false)]
    [InlineData(CompanionDevelopmentPlanningStatus.ChangedRevision, true)]
    [InlineData(CompanionDevelopmentPlanningStatus.SourceFailure, true)]
    [InlineData(CompanionDevelopmentPlanningStatus.Cancelled, true)]
    public void Failure_matrix_is_bilingual_safe_and_actionable_only_by_retry(
        CompanionDevelopmentPlanningStatus status,
        bool canRetry)
    {
        var english = CompanionDevelopmentViewModelMapper.MapFailure(
            status,
            TaiwuLanguage.English);
        var chinese = CompanionDevelopmentViewModelMapper.MapFailure(
            status,
            TaiwuLanguage.Chinese);

        Assert.Equal(canRetry, english.CanRetry);
        Assert.Equal(canRetry, chinese.CanRetry);
        Assert.NotEqual(english.Title, chinese.Title);
        Assert.NotEqual(english.Message, chinese.Message);
        Assert.DoesNotContain("_", english.Message);
        Assert.DoesNotContain("\\", english.Message);
    }

    [Fact]
    public void Every_ui_key_has_complete_bilingual_copy()
    {
        foreach (var key in Enum.GetValues<
                     TaiWuAPI.Localization.CompanionDevelopmentUiTextKey>())
        {
            var english = TaiWuAPI.Localization.CompanionDevelopmentUiText.Get(
                TaiwuLanguage.English,
                key);
            var chinese = TaiWuAPI.Localization.CompanionDevelopmentUiText.Get(
                TaiwuLanguage.Chinese,
                key);
            Assert.False(string.IsNullOrWhiteSpace(english));
            Assert.False(string.IsNullOrWhiteSpace(chinese));
            Assert.NotEqual(english, chinese);
        }
    }

    [Fact]
    public async Task Candidate_options_reuse_localized_approved_finder_names()
    {
        var result = await CompanionFinderTestData.ResultAsync(
            comprehensiveObjective: true);
        var finder = CompanionFinderViewModelMapper.Map(
            result,
            TaiwuLanguage.English,
            disciplineName: null,
            CompanionFinderViewModelMapper.MapDisciplines(
                CompanionFinderTestData.Disciplines(),
                TaiwuLanguage.English));

        var options = CompanionDevelopmentViewModelMapper.MapCandidates(finder);

        Assert.Equal(finder.Candidates.Count, options.Count);
        Assert.Equal(
            finder.Candidates.Select(item => item.DisplayName),
            options.Select(item => item.Name));
        Assert.DoesNotContain(
            options,
            option => option.Name.Contains(
                option.CharacterId.ToString(),
                StringComparison.Ordinal));
    }
}
