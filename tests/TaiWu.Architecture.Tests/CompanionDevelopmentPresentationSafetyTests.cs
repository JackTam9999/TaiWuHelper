using System.Reflection;
using TaiWuAPI.Presentation;
using Xunit;

namespace TaiWu.Architecture.Tests;

public sealed class CompanionDevelopmentPresentationSafetyTests
{
    [Fact]
    public void Result_component_consumes_only_localized_presentation_models()
    {
        var root = FindRepositoryRoot();
        var component = Read(root,
            "TaiWuAPI", "Components", "Companions",
            "CompanionDevelopmentResults.razor");
        var markup = component[..component.IndexOf("@code", StringComparison.Ordinal)];

        Assert.Contains("CompanionDevelopmentResultViewModel", component);
        Assert.DoesNotContain("TaiWu.Domain", component);
        Assert.DoesNotContain("TaiWu.Application.CompanionDevelopment", component);
        Assert.DoesNotContain("CharacterId", markup);
        Assert.DoesNotContain("Fingerprint", markup);
        Assert.DoesNotContain("Reference", markup);
        Assert.DoesNotContain("Identity", markup);
        Assert.DoesNotContain("Reason", markup);
        Assert.DoesNotContain("Exception", markup);
        Assert.DoesNotContain("Path", markup);
        Assert.Contains("<details", markup);
        Assert.Contains("<summary", markup);
        Assert.Contains("<dl", markup);
        Assert.Contains("role=\"note\"", markup);
        Assert.Contains("aria-live=\"polite\"", markup);
        Assert.Contains("inert=\"@IsPrevious\"", markup);
    }

    [Fact]
    public void Page_has_named_selection_one_read_only_workflow_and_safe_recovery()
    {
        var root = FindRepositoryRoot();
        var page = Read(root,
            "TaiWuAPI", "Components", "Pages",
            "CompanionDevelopment.razor");
        var markup = page[..page.IndexOf("@code", StringComparison.Ordinal)];

        Assert.Contains("@page \"/companion-development\"", page);
        Assert.Contains("IPlanCompanionDevelopment", page);
        Assert.Equal(1, Count(page, "PlanDevelopment.ExecuteAsync("));
        Assert.Contains("CompanionDevelopmentPlanningRequest.CurrentGapOnly(", page);
        Assert.Contains("IFindCompanionCandidates", page);
        Assert.Contains("candidate.Name", markup);
        Assert.Contains("candidate.Context", markup);
        Assert.DoesNotContain("CharacterId", markup);
        Assert.Contains("aria-live=\"polite\"", markup);
        Assert.Contains("role=\"alert\"", markup);
        Assert.Contains("type=\"number\"", markup);
        Assert.Contains("min=\"-32768\"", markup);
        Assert.Contains("max=\"32767\"", markup);
        Assert.DoesNotContain(
            new[]
            {
                "RecruitAsync", "TrainAsync", "TeachAsync", "EquipAsync",
                "MoveAsync", "AssignAsync", "ApplyAsync", "PersistAsync",
                "SaveAsync", "ControlAsync"
            },
            token => page.Contains(token, StringComparison.Ordinal));
    }

    [Fact]
    public void Presentation_models_do_not_expose_source_or_mutation_capabilities()
    {
        var types = typeof(CompanionDevelopmentResultViewModel).Assembly
            .GetExportedTypes()
            .Where(type => type.Namespace == "TaiWuAPI.Presentation"
                && type.Name.StartsWith(
                    "CompanionDevelopment",
                    StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(types);
        Assert.DoesNotContain(
            types.SelectMany(type => type.GetProperties()),
            property => property.Name.Contains("Path", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Raw", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Command", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Fingerprint", StringComparison.OrdinalIgnoreCase)
                || Forbidden(property.PropertyType));
    }

    [Fact]
    public void Responsive_print_copy_and_reduced_motion_contracts_are_explicit()
    {
        var root = FindRepositoryRoot();
        var styles = Read(root, "TaiWuAPI", "wwwroot", "app.css");
        var helper = Read(root, "TaiWuAPI", "wwwroot", "helper.js");
        var layout = Read(root,
            "TaiWuAPI", "Components", "Layout", "MainLayout.razor");

        Assert.Contains("width: min(959px", styles);
        Assert.Contains("@media (max-width: 959px)", styles);
        Assert.Contains("@media (max-width: 620px)", styles);
        Assert.Contains("@media (prefers-reduced-motion: reduce)", styles);
        Assert.Contains("@media print", styles);
        Assert.Contains(".development-disclosure:not([open])", styles);
        Assert.Contains("display: block !important", styles);
        Assert.Contains("copyElementText", helper);
        Assert.Contains("element.querySelectorAll(\"details\")", helper);
        Assert.Contains("disclosure.open = true", helper);
        Assert.Contains("navigator.clipboard.writeText(text)", helper);
        Assert.Contains("printPage", helper);
        Assert.Contains("window.print()", helper);
        Assert.Contains("href=\"/companion-development\"", layout);
    }

    [Fact]
    public void Mapper_does_not_leak_raw_api_identifiers_to_display_fields()
    {
        var mapper = Read(
            FindRepositoryRoot(),
            "TaiWuAPI", "Presentation",
            "CompanionDevelopmentViewModelMapper.cs");

        Assert.DoesNotContain(".IdentityMessage", mapper);
        Assert.DoesNotContain("FailureIdentity", mapper);
        Assert.DoesNotContain("RevisionIdentity", mapper);
        Assert.DoesNotContain("SourceIdentity", mapper);
        Assert.DoesNotContain(".Fingerprint", mapper);
        Assert.DoesNotContain(".CharacterReference", mapper);
        Assert.Contains("Limitation(item.Kind, language)", mapper);
        Assert.Contains("Evidence(item, language)", mapper);
    }

    private static bool Forbidden(Type type)
    {
        if (type.IsArray)
        {
            return Forbidden(type.GetElementType()!);
        }

        if (type.IsGenericType
            && type.GetGenericArguments().Any(Forbidden))
        {
            return true;
        }

        var assembly = type.Assembly.GetName().Name;
        return assembly is "TaiWu.Domain"
            or "TaiWu.Application"
            or "TaiWu.Infrastructure"
            or "GameData"
            || type == typeof(FileInfo)
            || type == typeof(DirectoryInfo)
            || type == typeof(Stream)
            || type == typeof(System.Diagnostics.Process)
            || type == typeof(MemberInfo)
            || type == typeof(Type)
            || type == typeof(object);
    }

    private static int Count(string value, string token)
    {
        var count = 0;
        var offset = 0;
        while ((offset = value.IndexOf(token, offset, StringComparison.Ordinal))
            >= 0)
        {
            count++;
            offset += token.Length;
        }

        return count;
    }

    private static string Read(string root, params string[] parts) =>
        File.ReadAllText(Path.Combine([root, .. parts]));

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "TaiWu.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            "Could not locate the repository root containing TaiWu.slnx.");
    }
}
