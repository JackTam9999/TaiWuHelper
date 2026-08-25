using System.Reflection;
using TaiWu.Application.CompanionDevelopment;
using Xunit;

namespace TaiWu.Architecture.Tests;

public sealed class CompanionDevelopmentPlanningSafetyTests
{
    private static readonly string[] ForbiddenTokens =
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
        ".Save(",
        ".Message",
        ".StackTrace"
    ];

    [Fact]
    public void Planning_workflow_reads_at_most_once_and_resolves_after_snapshot()
    {
        var root = FindRepositoryRoot();
        var path = Path.Combine(
            root,
            "src",
            "TaiWu.Application",
            "CompanionDevelopment",
            "PlanCompanionDevelopment.cs");
        var source = File.ReadAllText(path);
        var snapshotIndex = source.IndexOf(
            "var snapshot = read.Snapshot",
            StringComparison.Ordinal);
        var objectiveIndex = source.IndexOf(
            "var objective = ResolveObjective",
            StringComparison.Ordinal);
        var registryIndex = source.IndexOf(
            "VerifiedCompanionDevelopmentOpportunityRegistry",
            StringComparison.Ordinal);

        Assert.Equal(1, CountOccurrences(source, "_snapshotReader.ExecuteAsync("));
        Assert.True(snapshotIndex >= 0);
        Assert.True(objectiveIndex > snapshotIndex);
        Assert.True(registryIndex > objectiveIndex);
        Assert.Equal(1, CountOccurrences(source, "_baselineBuilder.Execute("));
        Assert.Equal(
            1,
            CountOccurrences(source, "CompanionDevelopmentGapAnalyzer.Analyze("));
        Assert.Equal(
            1,
            CountOccurrences(source, "CompanionDevelopmentPlanner.Plan("));
        Assert.Contains("ExecuteFromSnapshot", source);
        Assert.DoesNotContain(
            ForbiddenTokens,
            token => source.Contains(token, StringComparison.Ordinal));
    }

    [Fact]
    public void Planning_contracts_are_immutable_safe_and_not_stored_by_workflow()
    {
        var types = typeof(CompanionDevelopmentPlanningRequest).Assembly
            .GetExportedTypes()
            .Where(type => type.Namespace
                == "TaiWu.Application.CompanionDevelopment")
            .ToArray();
        var planningTypes = types.Where(type => type.Name.Contains(
            "Planning",
            StringComparison.Ordinal)).ToArray();
        var resultProperties = typeof(CompanionDevelopmentPlanningResult)
            .GetProperties();
        var workflowFields = typeof(PlanCompanionDevelopment).GetFields(
            BindingFlags.Instance
            | BindingFlags.NonPublic
            | BindingFlags.Public);

        Assert.NotEmpty(planningTypes);
        Assert.All(
            planningTypes.SelectMany(type => type.GetProperties()),
            property => Assert.False(property.CanWrite));
        Assert.DoesNotContain(
            resultProperties,
            property => property.Name.Contains(
                    "Path",
                    StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains(
                    "Raw",
                    StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains(
                    "Exception",
                    StringComparison.OrdinalIgnoreCase)
                || property.PropertyType == typeof(object));
        Assert.Equal(
            ["_baselineBuilder", "_snapshotReader", "_timeProvider"],
            workflowFields.Select(item => item.Name).Order(StringComparer.Ordinal));
        Assert.DoesNotContain(
            workflowFields,
            field => field.FieldType == typeof(CompanionDevelopmentSnapshot)
                || field.FieldType == typeof(CompanionDevelopmentPlanningResult));
        Assert.DoesNotContain(
            typeof(IPlanCompanionDevelopment).GetMethods(),
            method => method.Name.StartsWith("Set", StringComparison.Ordinal)
                || method.Name.StartsWith("Update", StringComparison.Ordinal)
                || method.Name.StartsWith("Observe", StringComparison.Ordinal)
                || method.Name.StartsWith("Persist", StringComparison.Ordinal));
    }

    private static int CountOccurrences(string value, string token)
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
