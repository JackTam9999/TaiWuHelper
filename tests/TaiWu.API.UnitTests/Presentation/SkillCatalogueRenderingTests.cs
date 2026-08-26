using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using System.Net;
using System.Text.RegularExpressions;
using TaiWu.Application.CombatSkills;
using TaiWu.Application.Localization;
using TaiWu.Domain.CombatSkills;
using TaiWu.Domain.CombatSnapshots;
using TaiWuAPI.Components.Pages;
using TaiWuAPI.Components.Skills;
using Xunit;

namespace TaiWu.API.UnitTests.Presentation;

public sealed partial class SkillCatalogueRenderingTests
{
    [Fact]
    public async Task Current_atlas_renders_search_filters_freshness_and_skill_cards()
    {
        var definition = Definition(456, "Black Blood Gu");
        var progress = Progress(
            42,
            456,
            new BreakthroughDirectionAvailability(true, false, []),
            PracticeDirection.Direct,
            mastered: true,
            simplified: true,
            activated: true,
            equipped: true);
        var (source, repository) = Current([definition]);
        var reader = ProgressReader([progress]);

        var html = await RenderPageAsync(source, repository, reader);
        var decodedHtml = WebUtility.HtmlDecode(html);
        var text = VisibleText(html);

        Assert.Contains("Your martial arts, mapped.", text);
        Assert.Contains("Catalogue Current", text);
        Assert.Contains("Derived progress cache", text);
        Assert.Contains("Clear local progress cache", text);
        Assert.Contains("Find a combat skill", text);
        Assert.Contains("Search in this language", html);
        Assert.Contains("Faction", text);
        Assert.Contains("All factions", text);
        Assert.Contains("data-faction-id=\"1\"", html);
        Assert.Contains("element-metal alignment-kind", html);
        Assert.Contains(
            "aria-label=\"Shaolin Sect · Metal Qi · Benevolent · All faction skills studied\"",
            decodedHtml);
        Assert.Contains("class=\"faction-study-complete-marker\">✓</span>", html);
        Assert.Contains("S ✓ Shaolin Sect Metal Qi · Benevolent", text);
        Assert.DoesNotContain("id=\"atlas-faction\"", html);
        Assert.Contains("Category All categories", text);
        Assert.Contains("Grade All grades", text);
        Assert.Contains("More catalogue and progress filters", text);
        Assert.Contains("Learned state", text);
        Assert.True(
            html.IndexOf("id=\"atlas-learned\"", StringComparison.Ordinal)
            < html.IndexOf(
                "class=\"atlas-advanced-filters\"",
                StringComparison.Ordinal));
        Assert.Contains("Breakthrough ready", text);
        Assert.Contains("Breakthrough completed", text);
        Assert.Contains("Attainment mastery", text);
        Assert.Contains("Equipped", text);
        Assert.Contains(
            "Finger 1/1/1",
            text);
        Assert.Contains(
            "title=\"1 Study complete (15/15) · 1 Learned · 1 skill · 0 Not learned\"",
            decodedHtml);
        Assert.Contains("Low grade 0 1 2 3 4 5 6 7 8 High grade", text);
        Assert.Contains("data-grade-order=\"low-to-high\"", html);
        Assert.Contains("Shaolin Sect", text);
        Assert.Contains("Black Blood Gu", text);
        Assert.Contains("class=\"skill-glyph\"", html);
        Assert.Contains("<span>B</span>", decodedHtml);
        Assert.Contains(
            "class=\"skill-atlas-card grade-5 status-learned is-equipped study-complete\"",
            html);
        Assert.Contains("data-grade=\"5\"", html);
        Assert.Contains("data-breakthrough-state=\"completed\"", html);
        Assert.Contains("data-equipped=\"true\"", html);
        Assert.Contains("data-study-complete=\"true\"", html);
        Assert.DoesNotContain("黑血蠱降", text);
        Assert.Contains("Learned", text);
        Assert.Contains("Broken through", text);
        Assert.Contains("Direct practice", text);
        Assert.Contains("Mastered", text);
        Assert.DoesNotContain("Mastered · Direct practice", text);
        Assert.Contains(
            "class=\"practice-marker direct\" data-practice-state=\"active\"",
            html);
        Assert.Contains("正 逆 Black Blood Gu", text);
        Assert.Contains("class=\"skill-status-legend\"", html);
        Assert.Contains("class=\"skill-card-name\">Black Blood Gu</span>", decodedHtml);
        Assert.Contains("class=\"skill-study-complete-marker\"", html);
        Assert.DoesNotContain("skill-card-status", html);
        Assert.DoesNotContain("progress-badge", html);
        Assert.Contains("<details", html);
        Assert.Contains("<summary", html);
        Assert.Contains("aria-busy=\"false\"", html);
        await reader.Received(1).ReadAsync(
            Arg.Is<CharacterCombatSkillProgressReadRequest>(request =>
                request != null
                && request.CharacterId == null
                && request.PreferredLanguage == CatalogueLanguage.English),
            Arg.Any<CancellationToken>());
        await source.Received(1).ReadAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Atlas_groups_by_category_and_orders_each_group_by_grade()
    {
        var definitions = new[]
        {
            Definition(
                701,
                "Lower Finger Skill",
                CombatSkillDiscipline.Finger,
                grade: 2),
            Definition(
                702,
                "Higher Finger Skill",
                CombatSkillDiscipline.Finger,
                grade: 8),
            Definition(
                703,
                "Agility Skill",
                CombatSkillDiscipline.Agility,
                grade: 4)
        };
        var progress = definitions
            .Select((definition, index) => Progress(
                42,
                definition.SkillId,
                new BreakthroughDirectionAvailability(true, false, []),
                PracticeDirection.Direct,
                mastered: true,
                simplified: false,
                activated: false,
                equipped: false,
                studyLabels: index == 1
                    ? Enumerable.Range(1, 14)
                        .Select(detail => $"Detail {detail}")
                        .ToArray()
                    : null))
            .ToArray();
        var (source, repository) = Current(definitions);

        var html = WebUtility.HtmlDecode(await RenderPageAsync(
            source,
            repository,
            ProgressReader(progress)));

        var agilityHeader = html.IndexOf(
            "id=\"skill-category-Agility\"",
            StringComparison.Ordinal);
        var fingerHeader = html.IndexOf(
            "id=\"skill-category-Finger\"",
            StringComparison.Ordinal);
        var higherSkill = html.IndexOf(
            "Higher Finger Skill",
            StringComparison.Ordinal);
        var lowerSkill = html.IndexOf(
            "Lower Finger Skill",
            StringComparison.Ordinal);

        Assert.True(agilityHeader >= 0);
        Assert.True(fingerHeader > agilityHeader);
        Assert.True(lowerSkill > fingerHeader);
        Assert.True(higherSkill > lowerSkill);
        Assert.Contains(
            "Finger 1/2/2",
            VisibleText(html));
        Assert.Contains(
            "title=\"1 Study complete (15/15) · 2 Learned · 2 skills · 0 Not learned\"",
            html);
        Assert.Contains(
            "class=\"skill-atlas-card grade-8 status-learned\"",
            html);
        Assert.Contains(
            "class=\"skill-atlas-card grade-2 status-learned study-complete\"",
            html);
    }

    [Fact]
    public async Task Faction_picker_uses_active_language_initial_and_profile_labels()
    {
        var definition = Definition(456, "Black Blood Gu");
        var progress = Progress(
            42,
            456,
            new BreakthroughDirectionAvailability(true, false, []),
            PracticeDirection.Direct,
            mastered: true,
            simplified: true,
            activated: true,
            equipped: true);
        var (source, repository) = Current([definition]);

        var html = await RenderPageAsync(
            source,
            repository,
            ProgressReader([progress]),
            TaiwuLanguage.Chinese);
        var decodedHtml = WebUtility.HtmlDecode(html);
        var text = VisibleText(html);

        Assert.Contains("少 ✓ 少林派 金剛 · 仁善", text);
        Assert.Contains("取得狀態 不限 已取得 未取得", text);
        Assert.Contains("低品 0 1 2 3 4 5 6 7 8 高品", text);
        Assert.Contains(
            "指法 1/1/1",
            text);
        Assert.Contains(
            "title=\"1 已完成（15/15 研讀） · 1 已取得 · 1 項功法 · 0 未取得\"",
            decodedHtml);
        Assert.Contains("element-metal alignment-kind", html);
        Assert.Contains(
            "aria-label=\"少林派 · 金剛 · 仁善 · 門派所有功法研讀完成\"",
            decodedHtml);
        Assert.Contains("class=\"faction-study-complete-marker\">✓</span>", decodedHtml);
        Assert.DoesNotContain("Shaolin Sect", text);
        Assert.DoesNotContain("Metal Qi", text);
        Assert.DoesNotContain("Benevolent", text);
    }

    [Fact]
    public async Task Missing_catalogue_renders_explicit_helper_cache_action()
    {
        var definition = Definition(456, "Black Blood Gu");
        var source = Source([definition]);
        var repository = Substitute.For<ICombatSkillCatalogueRepository>();
        repository.ReadStateAsync(Arg.Any<CancellationToken>())
            .Returns(new CombatSkillCatalogueRepositorySnapshot(
                CatalogueRepositoryState.Missing,
                sourceIdentity: null,
                definitionCount: 0,
                builtAtUtc: null));
        var reader = Substitute.For<ICharacterCombatSkillProgressReader>();

        var text = VisibleText(await RenderPageAsync(source, repository, reader));

        Assert.Contains("Local catalogue not built", text);
        Assert.Contains("Build local catalogue", text);
        Assert.DoesNotContain("Find a combat skill", text);
        Assert.Empty(reader.ReceivedCalls());
    }

    [Fact]
    public async Task Unsupported_sources_render_translated_nonrebuild_state()
    {
        var source = Substitute.For<ICombatSkillDefinitionSource>();
        source.ReadAsync(Arg.Any<CancellationToken>())
            .Returns(CombatSkillDefinitionSourceResult.UnsupportedVersion(
                "Unsupported test source."));
        var repository = Substitute.For<ICombatSkillCatalogueRepository>();
        var reader = Substitute.For<ICharacterCombatSkillProgressReader>();

        var text = VisibleText(await RenderPageAsync(
            source,
            repository,
            reader,
            TaiwuLanguage.Chinese));

        Assert.Contains("不支援已安裝的版本", text);
        Assert.Contains("此已安裝的 GameData 版本尚無經驗證的匯入器", text);
        Assert.DoesNotContain("建立本機功法目錄", text);
    }

    [Fact]
    public async Task Skill_card_shows_only_the_available_breakthrough_direction_in_grey()
    {
        var definition = Definition(686, "Cloud Formula");
        var progress = Progress(
            42,
            686,
            new BreakthroughDirectionAvailability(
                false,
                true,
                [PracticeDirection.Reverse]),
            activeDirection: null,
            mastered: false,
            simplified: false,
            activated: false,
            equipped: false);
        var entry = Entry(definition, progress);

        var html = await RenderCardAsync(entry, TaiwuLanguage.Chinese);
        var decodedHtml = WebUtility.HtmlDecode(html);
        var text = VisibleText(html);

        Assert.Contains("class=\"skill-glyph\"", html);
        Assert.Contains("<span>雲</span>", decodedHtml);
        Assert.Contains("雲術", text);
        Assert.DoesNotContain("少林派", text);
        Assert.DoesNotContain("品級 5", text);
        Assert.Contains("逆 雲術 ✓", text);
        Assert.Contains("data-breakthrough-state=\"ready\"", html);
        Assert.Contains(
            "class=\"practice-marker reverse\" data-practice-state=\"available\"",
            html);
        Assert.DoesNotContain(
            "class=\"practice-marker direct\" data-practice-state=\"available\"",
            html);
        Assert.DoesNotContain("skill-card-status", html);
        Assert.DoesNotContain("progress-badge", html);
        Assert.Contains(
            "title=\"雲術 · 已取得 · 可突破 · 逆練 · 15 / 15 已研讀\"",
            decodedHtml);
        Assert.Contains("15 / 15 已研讀", text);
        Assert.Contains("原始描述 原始說明", text);
        Assert.Contains("正練描述 正練說明", text);
        Assert.Contains("逆練描述 逆練說明", text);
        Assert.DoesNotContain("基礎佔格", text);
        Assert.DoesNotContain("目前有效佔格", text);
        Assert.Contains("data-description-kind=\"Effect\"", html);
        Assert.Contains("data-description-kind=\"DirectEffect\"", html);
        Assert.Contains("data-description-kind=\"ReverseEffect\"", html);
        Assert.Contains("class=\"skill-study-strip\"", html);
        Assert.Equal(
            15,
            Regex.Matches(html, "data-study-status=\"studied\"").Count);
        Assert.Contains("href=\"/skills/686\"", html);
        Assert.Contains("開啟完整功法詳情", text);
        Assert.Contains("role", html);
    }

    [Fact]
    public async Task Breakthrough_marker_orders_both_available_directions_before_name()
    {
        var definition = Definition(686, "Cloud Formula");
        var progress = Progress(
            42,
            686,
            new BreakthroughDirectionAvailability(
                false,
                true,
                [PracticeDirection.Reverse, PracticeDirection.Direct]),
            activeDirection: null,
            mastered: false,
            simplified: false,
            activated: false,
            equipped: false);

        var html = await RenderCardAsync(
            Entry(definition, progress),
            TaiwuLanguage.Chinese);
        var text = VisibleText(html);

        Assert.Contains("正 逆 雲術 ✓", text);
        Assert.Contains(
            "class=\"practice-marker direct\" data-practice-state=\"available\"",
            html);
        Assert.Contains(
            "class=\"practice-marker reverse\" data-practice-state=\"available\"",
            html);
    }

    [Fact]
    public async Task Skill_card_colours_the_red_and_blue_study_paths()
    {
        var definition = Definition(686, "Cloud Formula");
        string[] labels =
        [
            "承", "合", "解", "異", "獨",
            "修", "思", "源", "參", "藏",
            "用", "奇", "巧", "化", "絕"
        ];
        var progress = Progress(
            42,
            686,
            new BreakthroughDirectionAvailability(false, false, []),
            activeDirection: null,
            mastered: false,
            simplified: false,
            activated: false,
            equipped: false,
            studyLabels: labels);

        var html = await RenderCardAsync(
            Entry(definition, progress),
            TaiwuLanguage.Chinese);

        Assert.Equal(5, Regex.Matches(html, "study-path-red").Count);
        Assert.Equal(5, Regex.Matches(html, "study-path-blue").Count);
        Assert.Contains("data-breakthrough-state=\"not-ready\"", html);
        Assert.DoesNotContain("practice-marker", html);
    }

    [Fact]
    public async Task Completed_breakthrough_uses_direction_without_repeated_status()
    {
        var definition = Definition(686, "Cloud Formula");
        var progress = Progress(
            42,
            686,
            new BreakthroughDirectionAvailability(true, false, []),
            PracticeDirection.Reverse,
            mastered: true,
            simplified: false,
            activated: false,
            equipped: false);

        var html = await RenderCardAsync(
            Entry(definition, progress),
            TaiwuLanguage.Chinese);

        Assert.Contains(
            "class=\"practice-marker reverse\" data-practice-state=\"active\"",
            html);
        Assert.Contains("data-breakthrough-state=\"completed\"", html);
        Assert.DoesNotContain("skill-card-status", html);
        Assert.DoesNotContain("progress-badge", html);
    }

    [Fact]
    public async Task Completed_breakthrough_shows_unfinished_opposite_direction_in_grey()
    {
        var definition = Definition(606, "Berserk Blade");
        var progress = Progress(
            42,
            606,
            new BreakthroughDirectionAvailability(
                true,
                false,
                [],
                [PracticeDirection.Direct]),
            PracticeDirection.Direct,
            mastered: true,
            simplified: false,
            activated: true,
            equipped: true);

        var html = await RenderCardAsync(
            Entry(definition, progress),
            TaiwuLanguage.Chinese);

        Assert.Contains(
            "class=\"practice-marker direct\" data-practice-state=\"active\"",
            html);
        Assert.Contains(
            "class=\"practice-marker reverse\" data-practice-state=\"available\"",
            html);
        Assert.DoesNotContain(
            "class=\"practice-marker reverse\" data-practice-state=\"completed\"",
            html);
        var directionLine = html.IndexOf(
            "class=\"skill-card-direction-line\"",
            StringComparison.Ordinal);
        var nameLine = html.IndexOf(
            "class=\"skill-card-name-line\"",
            StringComparison.Ordinal);
        Assert.True(directionLine >= 0);
        Assert.True(nameLine > directionLine);
    }

    [Fact]
    public async Task Inactive_completed_preset_uses_its_direction_colour()
    {
        var definition = Definition(606, "Berserk Blade");
        var progress = Progress(
            42,
            606,
            new BreakthroughDirectionAvailability(
                true,
                false,
                [],
                [PracticeDirection.Direct, PracticeDirection.Reverse]),
            PracticeDirection.Direct,
            mastered: true,
            simplified: false,
            activated: true,
            equipped: true);

        var html = await RenderCardAsync(
            Entry(definition, progress),
            TaiwuLanguage.Chinese);

        Assert.Contains(
            "class=\"practice-marker direct\" data-practice-state=\"active\"",
            html);
        Assert.Contains(
            "class=\"practice-marker reverse\" data-practice-state=\"completed\"",
            html);
        Assert.DoesNotContain(
            "class=\"practice-marker reverse\" data-practice-state=\"available\"",
            html);
    }

    [Fact]
    public async Task Completed_other_preset_remains_coloured_when_current_slot_is_unbroken()
    {
        var definition = Definition(606, "Berserk Blade");
        var progress = Progress(
            42,
            606,
            new BreakthroughDirectionAvailability(
                false,
                true,
                [PracticeDirection.Reverse],
                [PracticeDirection.Direct]),
            activeDirection: null,
            mastered: false,
            simplified: false,
            activated: true,
            equipped: false);

        var html = await RenderCardAsync(
            Entry(definition, progress),
            TaiwuLanguage.Chinese);

        Assert.Contains(
            "class=\"practice-marker direct\" data-practice-state=\"completed\"",
            html);
        Assert.Contains(
            "class=\"practice-marker reverse\" data-practice-state=\"available\"",
            html);
    }

    [Fact]
    public async Task Atlas_includes_catalogue_skills_without_save_progress()
    {
        var learned = Definition(456, "Learned Skill");
        var unlearned = Definition(457, "Unlearned Skill");
        var progress = Progress(
            42,
            learned.SkillId,
            new BreakthroughDirectionAvailability(false, false, []),
            activeDirection: null,
            mastered: false,
            simplified: false,
            activated: false,
            equipped: false);
        var (source, repository) = Current([learned, unlearned]);

        var html = await RenderPageAsync(
            source,
            repository,
            ProgressReader([progress]));
        var text = VisibleText(html);

        Assert.Contains("Unlearned Skill", text);
        Assert.Contains("Not learned", text);
        Assert.Contains(
            "Finger 1/1/2",
            text);
        Assert.Contains(
            "title=\"1 Study complete (15/15) · 1 Learned · 2 skills · 1 Not learned\"",
            WebUtility.HtmlDecode(html));
        Assert.Contains(
            "class=\"skill-atlas-card grade-5 status-unlearned\"",
            html);
        Assert.Contains("data-learned-state=\"not-learned\"", html);
        Assert.DoesNotContain("faction-study-complete-marker", html);
        Assert.DoesNotContain("skill-card-status", html);
    }

    [Fact]
    public async Task Skill_card_keeps_an_unavailable_status_distinct_from_not_learned()
    {
        var definition = Definition(456, "Black Blood Gu");
        var entry = new CharacterCombatSkillAtlasEntry(
            definition.SkillId,
            progress: null,
            definition,
            new CombatSkillDisplayName(
                CatalogueLanguage.TraditionalChinese,
                definition.Names.Resolve(
                    CatalogueLanguage.TraditionalChinese),
                UsedFallback: false),
            SkillProgressField<bool>.Unavailable("test status unavailable"),
            SkillProgressField<int>.Unavailable("test cost unavailable"));

        var html = await RenderCardAsync(
            entry,
            TaiwuLanguage.Chinese);
        var decodedHtml = WebUtility.HtmlDecode(html);

        Assert.Contains("data-learned-state=\"unavailable\"", html);
        Assert.Contains("data-practice-state=\"unavailable\"", html);
        Assert.Contains("aria-label=\"狀態不可用\"", decodedHtml);
        Assert.DoesNotContain("status-unlearned", html);
    }

    [Fact]
    public async Task Equipped_skill_bolds_the_name_and_active_direction()
    {
        var progress = Progress(
            42,
            686,
            new BreakthroughDirectionAvailability(true, false, []),
            PracticeDirection.Direct,
            mastered: true,
            simplified: false,
            activated: false,
            equipped: true);

        var html = await RenderCardAsync(
            Entry(Definition(686, "Cloud Formula"), progress),
            TaiwuLanguage.Chinese);
        var decodedHtml = WebUtility.HtmlDecode(html);

        Assert.Contains(
            "class=\"skill-atlas-card grade-5 status-learned is-equipped study-complete\"",
            html);
        Assert.Contains(
            "class=\"practice-marker direct\" data-practice-state=\"active\"",
            html);
        Assert.Contains("class=\"skill-card-name\">雲術</span>", decodedHtml);
    }

    [Fact]
    public async Task Study_tick_requires_exactly_fifteen_read_details()
    {
        var labels = Enumerable.Range(1, 14)
            .Select(index => $"Detail {index}")
            .ToArray();
        var progress = Progress(
            42,
            686,
            new BreakthroughDirectionAvailability(false, false, []),
            activeDirection: null,
            mastered: false,
            simplified: false,
            activated: false,
            equipped: false,
            studyLabels: labels);

        var html = await RenderCardAsync(
            Entry(Definition(686, "Cloud Formula"), progress),
            TaiwuLanguage.Chinese);

        Assert.Contains("data-study-complete=\"false\"", html);
        Assert.DoesNotContain("skill-study-complete-marker", html);
    }

    [Fact]
    public async Task Expanded_skill_card_embeds_on_demand_missing_page_sources()
    {
        var pageSourceReader =
            Substitute.For<ICombatSkillPageSourceReader>();
        var progress = Progress(
            42,
            686,
            new BreakthroughDirectionAvailability(false, false, []),
            activeDirection: null,
            mastered: false,
            simplified: false,
            activated: false,
            equipped: false,
            notReadIndexes: new HashSet<int> { 0 });

        var html = await RenderCardAsync(
            Entry(Definition(686, "Cloud Formula"), progress),
            TaiwuLanguage.Chinese,
            pageSourceReader);

        Assert.Contains("compact-page-source-panel", html);
        Assert.Contains("查找缺少篇章", VisibleText(html));
        Assert.DoesNotContain("查找目前來源", VisibleText(html));
        Assert.Contains("data-missing-detail-id=\"outline-0\"", html);
        Assert.Contains("開啟完整功法詳情", VisibleText(html));
        Assert.Empty(pageSourceReader.ReceivedCalls());
    }

    private static async Task<string> RenderPageAsync(
        ICombatSkillDefinitionSource source,
        ICombatSkillCatalogueRepository repository,
        ICharacterCombatSkillProgressReader progressReader,
        TaiwuLanguage language = TaiwuLanguage.English)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(source);
        services.AddSingleton(repository);
        services.AddSingleton(progressReader);
        services.AddSingleton(
            Substitute.For<ICombatSkillPageSourceReader>());
        services.AddSingleton(
            Substitute.For<ICharacterCombatSkillProgressCacheMaintenance>());
        services.AddSingleton<CombatSkillCatalogueMaintenanceCoordinator>();
        services.AddSingleton<ReadCharacterCombatSkillAtlas>();
        services.AddSingleton<EnsureCombatSkillCatalogue>();
        services.AddSingleton<ClearCharacterCombatSkillProgressCache>();
        services.AddSingleton<FindCombatSkillPageSources>();
        var factionProfiles = Substitute.For<
            ICombatSkillFactionProfileSource>();
        factionProfiles.ReadAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new CombatSkillFactionProfile(
                    new CombatSkillFactionId(1),
                    CombatSkillElement.Metal,
                    CombatSkillFactionAlignment.Kind)
            ]);
        services.AddSingleton(factionProfiles);
        using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(
            provider,
            provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<
                CascadingValue<TaiwuLanguage>>(
                ParameterView.FromDictionary(
                    new Dictionary<string, object?>
                    {
                        [nameof(CascadingValue<TaiwuLanguage>.Value)] = language,
                        [nameof(CascadingValue<TaiwuLanguage>.ChildContent)] =
                            (RenderFragment)(builder =>
                            {
                                builder.OpenComponent<SkillCatalogue>(0);
                                builder.CloseComponent();
                            })
                    }));
            return output.ToHtmlString();
        });
    }

    private static async Task<string> RenderCardAsync(
        CharacterCombatSkillAtlasEntry entry,
        TaiwuLanguage language,
        ICombatSkillPageSourceReader? pageSourceReader = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(
            pageSourceReader
            ?? Substitute.For<ICombatSkillPageSourceReader>());
        services.AddSingleton<FindCombatSkillPageSources>();
        using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(
            provider,
            provider.GetRequiredService<ILoggerFactory>());

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<
                CascadingValue<TaiwuLanguage>>(
                ParameterView.FromDictionary(
                    new Dictionary<string, object?>
                    {
                        [nameof(CascadingValue<TaiwuLanguage>.Value)] = language,
                        [nameof(CascadingValue<TaiwuLanguage>.ChildContent)] =
                            (RenderFragment)(builder =>
                            {
                                builder.OpenComponent<SkillAtlasCard>(0);
                                builder.AddAttribute(
                                    1,
                                    nameof(SkillAtlasCard.Entry),
                                    entry);
                                builder.CloseComponent();
                            })
                    }));
            return output.ToHtmlString();
        });
    }

    private static CharacterCombatSkillAtlasEntry Entry(
        CombatSkillDefinition definition,
        CharacterCombatSkillProgress progress) => new(
            definition.SkillId,
            progress,
            definition,
            new CombatSkillDisplayName(
                CatalogueLanguage.TraditionalChinese,
                definition.Names.Resolve(
                    CatalogueLanguage.TraditionalChinese),
                UsedFallback: false),
            progress.Learned,
            SkillProgressField<int>.Available(
                2,
                new SkillProgressSource(
                    SkillProgressSourceKind.VerifiedRule,
                    "verified-rule:test",
                    "effective-grid-cost")));

    private static (
        ICombatSkillDefinitionSource Source,
        ICombatSkillCatalogueRepository Repository) Current(
            IReadOnlyList<CombatSkillDefinition> definitions)
    {
        var repository = Substitute.For<ICombatSkillCatalogueRepository>();
        repository.ReadStateAsync(Arg.Any<CancellationToken>())
            .Returns(new CombatSkillCatalogueRepositorySnapshot(
                CatalogueRepositoryState.Ready,
                CurrentIdentity,
                definitions.Count,
                DateTimeOffset.Parse("2026-08-02T12:00:00Z")));
        repository.QueryAsync(
                Arg.Any<CombatSkillCatalogueFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(definitions);
        return (Source(definitions), repository);
    }

    private static ICombatSkillDefinitionSource Source(
        IReadOnlyList<CombatSkillDefinition> definitions)
    {
        var source = Substitute.For<ICombatSkillDefinitionSource>();
        source.ReadAsync(Arg.Any<CancellationToken>())
            .Returns(CombatSkillDefinitionSourceResult.Available(
                CurrentIdentity,
                definitions));
        return source;
    }

    private static ICharacterCombatSkillProgressReader ProgressReader(
        IReadOnlyList<CharacterCombatSkillProgress> progress)
    {
        var reader = Substitute.For<ICharacterCombatSkillProgressReader>();
        reader.ReadAsync(
                Arg.Any<CharacterCombatSkillProgressReadRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(CharacterCombatSkillProgressReadResult.Available(
                new CharacterCombatSkillProgressMetadata(
                    progress[0].SaveSnapshot,
                    "1.0.0-test"),
                progress));
        return reader;
    }

    private static CombatSkillDefinition Definition(
        int skillId,
        string english,
        CombatSkillDiscipline category = CombatSkillDiscipline.Finger,
        int grade = 5)
    {
        var source = new CatalogueSourceReference(
            CatalogueSourceKind.GameData,
            "gamedata:test",
            $"combat-skill:{skillId}");
        return new CombatSkillDefinition(
            skillId,
            new CombatSkillLocalizedNames(
                [
                    new LocalizedCombatSkillName(
                        CatalogueLanguage.TraditionalChinese,
                        skillId == 686 ? "雲術" : "黑血蠱降",
                        new CatalogueSourceReference(
                            CatalogueSourceKind.TraditionalChineseLanguageResource,
                            "language-cnh:test",
                            $"combat-skill-name:{skillId}")),
                    new LocalizedCombatSkillName(
                        CatalogueLanguage.English,
                        english,
                        new CatalogueSourceReference(
                            CatalogueSourceKind.EnglishLanguageResource,
                            "language-en:test",
                            $"combat-skill-name:{skillId}"))
                ]),
            CatalogueField<CombatSkillDiscipline>.Available(
                category,
                source),
            CatalogueField<CombatSkillGrade>.Available(
                new CombatSkillGrade(grade),
                source),
            CatalogueField<CombatSkillFactionId>.Available(
                new CombatSkillFactionId(1),
                source),
            CatalogueField<CombatSkillElement>.Available(
                CombatSkillElement.Wood,
                source),
            CatalogueField<CombatSkillEquipmentType>.Available(
                CombatSkillEquipmentType.Attack,
                source),
            CatalogueField<CombatSkillGridCost>.Available(
                new CombatSkillGridCost(3),
                source),
            CatalogueField<SkillSlotContribution>.Unavailable("test"),
            requirements: null,
            new CombatSkillTimingDefinition(
                CatalogueField<int>.Unavailable("test"),
                CatalogueField<int>.Unavailable("test"),
                CatalogueField<int>.Unavailable("test")),
            new CombatSkillEffectReferences(
                CatalogueField<CombatSkillEffectId>.Unavailable("test"),
                CatalogueField<CombatSkillEffectId>.Unavailable("test"),
                CatalogueField<CombatSkillEffectId>.Unavailable("test")),
            [
                new RawCombatSkillDescription(
                    RawCombatSkillDescriptionKind.Effect,
                    CatalogueLanguage.TraditionalChinese,
                    "原始說明",
                    new CatalogueSourceReference(
                        CatalogueSourceKind.TraditionalChineseLanguageResource,
                        "language-cnh:test",
                        $"combat-skill-description:{skillId}")),
                new RawCombatSkillDescription(
                    RawCombatSkillDescriptionKind.Effect,
                    CatalogueLanguage.English,
                    "Original description text",
                    new CatalogueSourceReference(
                        CatalogueSourceKind.EnglishLanguageResource,
                        "language-en:test",
                        $"combat-skill-description:{skillId}")),
                new RawCombatSkillDescription(
                    RawCombatSkillDescriptionKind.DirectEffect,
                    CatalogueLanguage.TraditionalChinese,
                    "正練說明",
                    new CatalogueSourceReference(
                        CatalogueSourceKind.TraditionalChineseLanguageResource,
                        "special-effect-language-cnh:test",
                        "special-effect-description:331")),
                new RawCombatSkillDescription(
                    RawCombatSkillDescriptionKind.DirectEffect,
                    CatalogueLanguage.English,
                    "Direct-practice description text",
                    new CatalogueSourceReference(
                        CatalogueSourceKind.EnglishLanguageResource,
                        "special-effect-language-en:test",
                        "special-effect-description:331")),
                new RawCombatSkillDescription(
                    RawCombatSkillDescriptionKind.ReverseEffect,
                    CatalogueLanguage.TraditionalChinese,
                    "逆練說明",
                    new CatalogueSourceReference(
                        CatalogueSourceKind.TraditionalChineseLanguageResource,
                        "special-effect-language-cnh:test",
                        "special-effect-description:1057")),
                new RawCombatSkillDescription(
                    RawCombatSkillDescriptionKind.ReverseEffect,
                    CatalogueLanguage.English,
                    "Reverse-practice description text",
                    new CatalogueSourceReference(
                        CatalogueSourceKind.EnglishLanguageResource,
                        "special-effect-language-en:test",
                        "special-effect-description:1057"))
            ],
            source);
    }

    private static CharacterCombatSkillProgress Progress(
        int characterId,
        int skillId,
        BreakthroughDirectionAvailability breakthrough,
        PracticeDirection? activeDirection,
        bool mastered,
        bool simplified,
        bool activated,
        bool equipped,
        IReadOnlyList<string>? studyLabels = null,
        IReadOnlySet<int>? notReadIndexes = null)
    {
        var source = new SkillProgressSource(
            SkillProgressSourceKind.SaveSnapshot,
            $"save:{new string('E', 64)}",
            "test");
        var labels = studyLabels
            ?? Enumerable.Range(1, 15)
                .Select(index => $"Detail {index}")
                .ToArray();
        var details = labels
            .Select((label, index) => new CombatSkillStudyDetailProgress(
                $"outline-{index}",
                index,
                CombatSkillStudyDetailGroup.Outline,
                CatalogueField<string>.Available(
                    label,
                    new CatalogueSourceReference(
                        CatalogueSourceKind.EnglishLanguageResource,
                        "language-en:test",
                        $"detail:{index}")),
                SkillProgressField<CombatSkillStudyState>.Available(
                    notReadIndexes?.Contains(index) == true
                        ? CombatSkillStudyState.NotRead
                        : CombatSkillStudyState.Read,
                    source),
                SkillProgressField<bool>.Available(activated, source)))
            .ToArray();
        return new CharacterCombatSkillProgress(
            characterId,
            new SaveSnapshotIdentity(
                new string('E', 64),
                DateTimeOffset.Parse("2026-08-02T12:00:00Z")),
            skillId,
            SkillProgressField<bool>.Available(true, source),
            new CombatSkillProficiencyProgress(
                SkillProgressField<int>.Available(50, source),
                SkillProgressField<int>.Available(100, source)),
            new CombatSkillPowerProgress(
                SkillProgressField<int>.Available(113, source),
                SkillProgressField<int>.Available(100, source),
                CombatSkillPowerContext.OutOfCombat),
            details,
            SkillProgressField<BreakthroughDirectionAvailability>.Available(
                breakthrough,
                source),
            activeDirection.HasValue
                ? SkillProgressField<PracticeDirection>.Available(
                    activeDirection.Value,
                    source)
                : SkillProgressField<PracticeDirection>.Unavailable("test"),
            SkillProgressField<bool>.Available(mastered, source),
            SkillProgressField<bool>.Available(simplified, source),
            SkillProgressField<bool>.Available(activated, source),
            SkillProgressField<bool>.Available(equipped, source));
    }

    private static string VisibleText(string html)
    {
        var withoutTags = HtmlTagPattern().Replace(html, " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        return WhitespacePattern().Replace(decoded, " ").Trim();
    }

    private static CombatSkillCatalogueSourceIdentity CurrentIdentity { get; } =
        new(
            "1.0.0-test",
            1,
            new string('0', 64),
            new string('A', 64),
            new string('B', 64));

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagPattern();

    [GeneratedRegex("\\s+")]
    private static partial Regex WhitespacePattern();
}
