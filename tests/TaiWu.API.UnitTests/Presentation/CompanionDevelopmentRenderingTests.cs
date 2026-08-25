using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NSubstitute;
using TaiWu.Application.CompanionCandidates;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Application.Localization;
using TaiWuAPI.Components.Companions;
using TaiWuAPI.Components.Pages;
using TaiWuAPI.Presentation;
using Xunit;

namespace TaiWu.API.UnitTests.Presentation;

public sealed partial class CompanionDevelopmentRenderingTests
{
    [Fact]
    public async Task Gap_result_separates_current_target_and_gap_without_raw_ids()
    {
        var model = CompanionDevelopmentViewModelMapper.Map(
            CompanionDevelopmentPresentationTestData.Result(),
            TaiwuLanguage.English,
            "Lin Qing",
            "Example martial discipline");

        var html = await RenderResultsAsync(model, TaiwuLanguage.English);
        var text = VisibleText(html);

        Assert.Contains("Development gap confirmed", text);
        Assert.Contains("Lin Qing", text);
        Assert.Contains("Example martial discipline", text);
        Assert.Contains("Current saved value 40 saved-base aptitude points", text);
        Assert.Contains("Explicit target 50 saved-base aptitude points", text);
        Assert.Contains("Confirmed gap 10 saved-base aptitude points", text);
        Assert.Contains("No verified phase is available", text);
        Assert.Contains("No version-matched development opportunities", text);
        Assert.Contains("Evidence report", text);
        Assert.Contains("Search bounds and coverage", text);
        Assert.Contains("Copy result", text);
        Assert.Contains("Print result", text);
        Assert.Contains("<details", html);
        Assert.DoesNotContain("companion:9", html, StringComparison.Ordinal);
        Assert.DoesNotContain("CURRENT_FACT", html, StringComparison.Ordinal);
        Assert.DoesNotContain("REACHABILITY", html, StringComparison.Ordinal);
        Assert.DoesNotContain(
            CompanionDevelopmentPresentationTestData.Sha,
            html,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Chinese_result_preserves_values_states_and_complete_copy()
    {
        var model = CompanionDevelopmentViewModelMapper.Map(
            CompanionDevelopmentPresentationTestData.Result(),
            TaiwuLanguage.Chinese,
            "林青",
            "範例武學類別");

        var html = await RenderResultsAsync(model, TaiwuLanguage.Chinese);
        var text = VisibleText(html);

        Assert.Contains("已確認培養差距", text);
        Assert.Contains("林青", text);
        Assert.Contains("範例武學類別", text);
        Assert.Contains("目前存檔值 40 存檔基礎資質點數", text);
        Assert.Contains("明確目標 50 存檔基礎資質點數", text);
        Assert.Contains("已確認差距 10 存檔基礎資質點數", text);
        Assert.Contains("沒有可用的已驗證階段", text);
        Assert.Contains("證據報告", text);
        Assert.Contains("複製結果", text);
        Assert.Contains("列印結果", text);
        Assert.DoesNotContain("GapReported", text);
        Assert.DoesNotContain("ConfiguredSave", text);
    }

    [Theory]
    [InlineData(TaiwuLanguage.English)]
    [InlineData(TaiwuLanguage.Chinese)]
    public async Task Full_plan_contract_renders_phases_steps_and_disclosures(
        TaiwuLanguage language)
    {
        var model = CompanionDevelopmentPresentationTestData.FullModel(language);

        var html = await RenderResultsAsync(model, language);
        var text = VisibleText(html);

        Assert.Contains(language == TaiwuLanguage.Chinese
            ? "下一個已驗證階段"
            : "Next verified phase", text);
        Assert.Contains(language == TaiwuLanguage.Chinese ? "第 1 階段" : "Phase 1", text);
        Assert.Contains(language == TaiwuLanguage.Chinese
            ? "有條件的後續階段"
            : "Conditional later phases", text);
        Assert.Contains(language == TaiwuLanguage.Chinese ? "第 2 階段" : "Phase 2", text);
        Assert.Contains(language == TaiwuLanguage.Chinese
            ? "已驗證貢獻"
            : "Verified contribution", text);
        Assert.Contains(language == TaiwuLanguage.Chinese
            ? "重新讀取檢查點"
            : "Refresh checkpoint", text);
        Assert.Contains(language == TaiwuLanguage.Chinese
            ? "替代培養路徑"
            : "Alternative development path", text);
        Assert.Contains(language == TaiwuLanguage.Chinese
            ? "已拒絕或未解決的機會"
            : "Rejected or unresolved opportunities", text);
        Assert.Contains(language == TaiwuLanguage.Chinese
            ? "培養目標衝突"
            : "Development objective conflict", text);
        Assert.Contains("<summary", html);
        Assert.Contains("<dl", html);
        Assert.Contains("role=\"note\"", html);
    }

    [Fact]
    public async Task Previous_result_is_inert_and_announced()
    {
        var html = await RenderResultsAsync(
            CompanionDevelopmentPresentationTestData.FullModel(
                TaiwuLanguage.English),
            TaiwuLanguage.English,
            isPrevious: true);
        var text = VisibleText(html);

        Assert.Contains("Previous result", text);
        Assert.Contains("inert", html);
        Assert.Contains("aria-disabled=\"true\"", html);
        Assert.Contains("role=\"status\"", html);
    }

    [Fact]
    public async Task Page_starts_with_named_options_semantic_controls_and_live_region()
    {
        var finderResult = await CompanionFinderTestData.ResultAsync(
            comprehensiveObjective: true);
        var finder = Substitute.For<IFindCompanionCandidates>();
        finder.ExecuteAsync(
                Arg.Any<CompanionFinderRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(finderResult);
        var disciplines = Substitute.For<ICompanionDisciplineDisplaySource>();
        disciplines.ReadAsync(Arg.Any<CancellationToken>())
            .Returns(CompanionFinderTestData.Disciplines());

        var html = await RenderPageAsync(
            finder,
            disciplines,
            TaiwuLanguage.English);
        var text = VisibleText(html);

        Assert.Contains("Choose one companion and objective", text);
        Assert.Contains("Synthetic Person A", text);
        Assert.Contains("Martial discipline 1", text);
        Assert.Contains("Saved base martial aptitude target", text);
        Assert.Contains("Succession readiness is not a development objective", text);
        Assert.Contains("not remaining lifespan", text);
        Assert.Contains("id=\"development-candidate-select\"", html);
        Assert.Contains("id=\"development-objective-select\"", html);
        Assert.Contains("id=\"development-discipline-select\"", html);
        Assert.Contains("type=\"number\"", html);
        Assert.Contains("aria-live=\"polite\"", html);
        Assert.DoesNotContain("31001", html, StringComparison.Ordinal);
        Assert.DoesNotContain("COMPREHENSIVE_BASE_CAPABILITY", html,
            StringComparison.Ordinal);
    }

    private static async Task<string> RenderResultsAsync(
        CompanionDevelopmentResultViewModel model,
        TaiwuLanguage language,
        bool isPrevious = false)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<IJSRuntime>());
        using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(
            provider,
            provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<
                CascadingValue<TaiwuLanguage>>(
                ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(CascadingValue<TaiwuLanguage>.Value)] = language,
                    [nameof(CascadingValue<TaiwuLanguage>.ChildContent)] =
                        (RenderFragment)(builder =>
                        {
                            builder.OpenComponent<CompanionDevelopmentResults>(0);
                            builder.AddAttribute(
                                1,
                                nameof(CompanionDevelopmentResults.Model),
                                model);
                            builder.AddAttribute(
                                2,
                                nameof(CompanionDevelopmentResults.IsPrevious),
                                isPrevious);
                            builder.CloseComponent();
                        })
                }));
            return output.ToHtmlString();
        });
    }

    private static async Task<string> RenderPageAsync(
        IFindCompanionCandidates finder,
        ICompanionDisciplineDisplaySource disciplines,
        TaiwuLanguage language)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(finder);
        services.AddSingleton(disciplines);
        services.AddSingleton(Substitute.For<IPlanCompanionDevelopment>());
        services.AddSingleton(Substitute.For<IJSRuntime>());
        using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(
            provider,
            provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<
                CascadingValue<TaiwuLanguage>>(
                ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(CascadingValue<TaiwuLanguage>.Value)] = language,
                    [nameof(CascadingValue<TaiwuLanguage>.ChildContent)] =
                        (RenderFragment)(builder =>
                        {
                            builder.OpenComponent<CompanionDevelopment>(0);
                            builder.CloseComponent();
                        })
                }));
            return output.ToHtmlString();
        });
    }

    private static string VisibleText(string html)
    {
        var withoutTags = HtmlTagPattern().Replace(html, " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        return WhitespacePattern().Replace(decoded, " ").Trim();
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagPattern();

    [GeneratedRegex("\\s+")]
    private static partial Regex WhitespacePattern();
}
