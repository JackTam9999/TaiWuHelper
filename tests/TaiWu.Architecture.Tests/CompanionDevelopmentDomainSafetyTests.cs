using System.Reflection;
using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Architecture.Tests;

public sealed class CompanionDevelopmentDomainSafetyTests
{
    private static readonly string[] ForbiddenOpportunityTokens =
    [
        "File.Write",
        "File.Open",
        "Directory.",
        "Process.",
        "HttpClient",
        "Socket",
        "System.Reflection",
        "DllImport",
        "SendInput",
        "GameData.",
        ".Save("
    ];

    [Fact]
    public void Companion_development_domain_has_no_outward_dependency_or_mutation_surface()
    {
        var assembly = typeof(CompanionDevelopmentObjective).Assembly;
        var types = assembly.GetExportedTypes()
            .Where(type => type.Namespace == "TaiWu.Domain.CompanionDevelopment")
            .ToArray();
        var properties = types.SelectMany(type => type.GetProperties()).ToArray();
        var methods = types.SelectMany(type => type.GetMethods(
            BindingFlags.Instance
            | BindingFlags.Static
            | BindingFlags.Public
            | BindingFlags.DeclaredOnly));

        Assert.NotEmpty(types);
        Assert.All(properties, property => Assert.False(property.CanWrite));
        Assert.DoesNotContain(
            properties,
            property => property.Name.Contains("Path", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Command", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Label", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Language", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            methods,
            method => method.Name.StartsWith("Set", StringComparison.Ordinal)
                || method.Name.StartsWith("Update", StringComparison.Ordinal)
                || method.Name.StartsWith("Train", StringComparison.Ordinal)
                || method.Name.StartsWith("Teach", StringComparison.Ordinal)
                || method.Name.StartsWith("Equip", StringComparison.Ordinal)
                || method.Name.StartsWith("Assign", StringComparison.Ordinal)
                || method.Name.StartsWith("Transfer", StringComparison.Ordinal)
                || method.Name.StartsWith("Persist", StringComparison.Ordinal));
        Assert.DoesNotContain(
            types.SelectMany(PublicSignatureTypes),
            type => type.Namespace?.StartsWith("TaiWu.Application", StringComparison.Ordinal) == true
                || type.Namespace?.StartsWith("TaiWu.Infrastructure", StringComparison.Ordinal) == true
                || type.Namespace?.StartsWith("TaiWuAPI", StringComparison.Ordinal) == true
                || type.Namespace?.StartsWith("GameData", StringComparison.Ordinal) == true
                || type == typeof(FileInfo)
                || type == typeof(DirectoryInfo)
                || type == typeof(Stream)
                || type == typeof(System.Diagnostics.Process)
                || type == typeof(System.Net.Http.HttpClient));
    }

    [Fact]
    public void Production_opportunity_registry_is_empty_typed_and_non_interfering()
    {
        var root = FindRepositoryRoot();
        var directory = Path.Combine(
            root,
            "src",
            "TaiWu.Domain",
            "CompanionDevelopment");
        var source = string.Join(
            Environment.NewLine,
            Directory.GetFiles(directory, "*.cs", SearchOption.TopDirectoryOnly)
                .Select(File.ReadAllText));
        var registrySource = File.ReadAllText(Path.Combine(
            directory,
            "CompanionDevelopmentOpportunityRegistry.cs"));

        Assert.Contains("opportunities: []", registrySource);
        Assert.Contains("candidateLimit: 0", registrySource);
        Assert.Contains("NoAuthorizedOpportunity", registrySource);
        Assert.Contains("OpportunityUnsupported", registrySource);
        Assert.DoesNotContain(
            ForbiddenOpportunityTokens,
            token => source.Contains(token, StringComparison.Ordinal));
    }

    [Fact]
    public void Gap_only_planner_cannot_create_an_actionable_phase()
    {
        var root = FindRepositoryRoot();
        var planner = File.ReadAllText(Path.Combine(
            root,
            "src",
            "TaiWu.Domain",
            "CompanionDevelopment",
            "CompanionDevelopmentPlanner.cs"));
        var hardGateIndex = planner.IndexOf(
            "var gateOutcome = GateOutcome(evaluation)",
            StringComparison.Ordinal);
        var contributionSelectionIndex = planner.IndexOf(
            "var candidates = Enumerate(",
            StringComparison.Ordinal);

        Assert.True(hardGateIndex >= 0);
        Assert.True(contributionSelectionIndex > hardGateIndex);
        Assert.DoesNotContain(
            "CompanionDevelopmentPlanOutcome.PlanAvailable",
            planner);
        Assert.DoesNotContain("NumericValue", planner);
        Assert.DoesNotContain("CategoricalValueIdentity", planner);
        Assert.DoesNotContain("Score", planner);
        Assert.Contains("phaseCount: 0", planner);
        Assert.Contains("stepCount: 0", planner);
        Assert.Contains("exploredCombinationCount: 0", planner);
        Assert.Contains("retainedAlternativeCount: 0", planner);
        Assert.Contains("phases: []", planner);
        Assert.Contains("alternatives: []", planner);
    }

    private static IEnumerable<Type> PublicSignatureTypes(Type type)
    {
        yield return type;
        foreach (var property in type.GetProperties(
                     BindingFlags.Instance | BindingFlags.Public))
        {
            yield return Unwrap(property.PropertyType);
        }

        foreach (var constructor in type.GetConstructors())
        {
            foreach (var parameter in constructor.GetParameters())
            {
                yield return Unwrap(parameter.ParameterType);
            }
        }

        foreach (var method in type.GetMethods(
                     BindingFlags.Instance
                     | BindingFlags.Static
                     | BindingFlags.Public
                     | BindingFlags.DeclaredOnly))
        {
            yield return Unwrap(method.ReturnType);
            foreach (var parameter in method.GetParameters())
            {
                yield return Unwrap(parameter.ParameterType);
            }
        }
    }

    private static Type Unwrap(Type type)
    {
        if (type.IsArray)
        {
            return type.GetElementType()!;
        }

        if (type.IsGenericType)
        {
            return type.GetGenericArguments().Last();
        }

        return Nullable.GetUnderlyingType(type) ?? type;
    }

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
