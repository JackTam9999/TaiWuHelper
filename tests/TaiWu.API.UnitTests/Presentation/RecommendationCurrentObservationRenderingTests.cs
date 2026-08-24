using System.Text.RegularExpressions;
using TaiWu.Application.Localization;
using TaiWu.Domain.CombatSnapshots;
using TaiWuAPI.Components.Recommendations;
using TaiWuAPI.Presentation;
using Xunit;

namespace TaiWu.API.UnitTests.Presentation;

public sealed partial class RecommendationComponentRenderingTests
{
    [Fact]
    public async Task Current_observation_starts_disabled_with_bilingual_guidance()
    {
        var english = await RenderAsync<CurrentLoadoutObservationForm>(
            new Dictionary<string, object?>
            {
                [nameof(CurrentLoadoutObservationForm.State)] =
                    new CurrentLoadoutObservationEditorState()
            });
        var chinese = await RenderAsync<CurrentLoadoutObservationForm>(
            new Dictionary<string, object?>
            {
                [nameof(CurrentLoadoutObservationForm.State)] =
                    new CurrentLoadoutObservationEditorState(),
                [nameof(CurrentLoadoutObservationForm.Language)] =
                    TaiwuLanguage.Chinese
            },
            TaiwuLanguage.Chinese);

        Assert.Contains(
            "Report the complete displayed player loadout",
            VisibleText(english));
        Assert.Contains("disabled", english);
        Assert.Contains(
            "Get an initial recommendation to load available skill names",
            VisibleText(english));
        Assert.DoesNotContain("id=\"current-neigong-used\"", english);
        Assert.Contains("回報畫面顯示的完整玩家運功", VisibleText(chinese));
        Assert.Contains("尚未套用目前玩家觀察", VisibleText(chinese));
    }

    [Fact]
    public async Task Enabled_current_observation_renders_complete_accessible_schema()
    {
        var state = new CurrentLoadoutObservationEditorState();
        state.SetEnabled(enabled: true, hasInitialRecommendation: true);

        var html = await RenderAsync<CurrentLoadoutObservationForm>(
            Parameters(state));
        var text = VisibleText(html);

        Assert.Contains("Displayed category budgets", text);
        Assert.Contains("Displayed universal slots", text);
        Assert.Contains("Neigong (內功)", text);
        Assert.Contains("Attack (摧破)", text);
        Assert.Contains("Currently unallocated", text);
        Assert.Contains("id=\"current-neigong-used\"", html);
        Assert.Contains("id=\"current-neigong-capacity\"", html);
        Assert.Contains("id=\"current-universal-total\"", html);
        Assert.Contains("id=\"current-universal-unallocated\"", html);
        Assert.Contains("aria-describedby=", html);
        Assert.Contains("aria-live=\"polite\"", html);
        Assert.Contains("role=\"status\"", html);
        Assert.Equal(16, Regex.Matches(html, "type=\"number\"").Count);
    }

    [Fact]
    public async Task Recommendation_without_skill_options_still_allows_budget_observation()
    {
        var state = new CurrentLoadoutObservationEditorState();
        state.SetEnabled(enabled: true, hasInitialRecommendation: true);

        var html = await RenderAsync<CurrentLoadoutObservationForm>(
            new Dictionary<string, object?>
            {
                [nameof(CurrentLoadoutObservationForm.State)] = state,
                [nameof(CurrentLoadoutObservationForm.HasInitialRecommendation)] =
                    true
            });

        Assert.DoesNotContain(
            "Get an initial recommendation to load available skill names",
            VisibleText(html));
        Assert.Contains("id=\"current-neigong-used\"", html);
        Assert.Contains("id=\"current-universal-unallocated\"", html);
        Assert.Equal(16, Regex.Matches(html, "type=\"number\"").Count);
    }

    [Fact]
    public async Task Invalid_current_observation_renders_alert_and_chinese_actions()
    {
        var state = new CurrentLoadoutObservationEditorState();
        state.SetEnabled(enabled: true, hasInitialRecommendation: true);
        Assert.False(state.TryCreateRequest(
            DateTimeOffset.Parse("2026-08-22T12:00:00Z"),
            Options(),
            out _));

        var english = await RenderAsync<CurrentLoadoutObservationForm>(
            Parameters(state));
        var chineseParameters = Parameters(state);
        chineseParameters[nameof(CurrentLoadoutObservationForm.Language)] =
            TaiwuLanguage.Chinese;
        var chinese = await RenderAsync<CurrentLoadoutObservationForm>(
            chineseParameters,
            TaiwuLanguage.Chinese);

        Assert.Contains("role=\"alert\"", english);
        Assert.Contains("tabindex=\"-1\"", english);
        Assert.Contains(
            "Enter every displayed budget and universal-slot value",
            VisibleText(english));
        Assert.Contains("套用目前觀察", VisibleText(chinese));
        Assert.Contains("清除目前觀察", VisibleText(chinese));
        Assert.Contains("請輸入所有畫面格數與萬用格數值", VisibleText(chinese));
    }

    private static Dictionary<string, object?> Parameters(
        CurrentLoadoutObservationEditorState state) => new()
    {
        [nameof(CurrentLoadoutObservationForm.State)] = state,
        [nameof(CurrentLoadoutObservationForm.SkillOptions)] = Options(),
        [nameof(CurrentLoadoutObservationForm.HasInitialRecommendation)] = true
    };

    private static CurrentLoadoutObservationSkillOption[] Options() =>
    [
        new(0, "Inner", SkillCategory.Neigong),
        new(604, "Attack", SkillCategory.Attack),
        new(134, "Agility", SkillCategory.Agility),
        new(303, "Defense", SkillCategory.Defense),
        new(267, "Assistance", SkillCategory.Assistance)
    ];
}
