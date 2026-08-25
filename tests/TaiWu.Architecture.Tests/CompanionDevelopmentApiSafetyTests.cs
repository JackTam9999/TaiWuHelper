using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using TaiWuAPI.Contracts.CompanionDevelopment;
using TaiWuAPI.Controllers;
using Xunit;

namespace TaiWu.Architecture.Tests;

public sealed class CompanionDevelopmentApiSafetyTests
{
    [Fact]
    public void Public_contract_is_api_owned_and_carries_no_local_capability()
    {
        var types = typeof(CompanionDevelopmentApiRequest).Assembly
            .GetExportedTypes()
            .Where(type => type.Namespace
                == "TaiWuAPI.Contracts.CompanionDevelopment")
            .ToArray();

        Assert.NotEmpty(types);
        foreach (var type in types)
        {
            Assert.All(type.GetProperties(), property =>
            {
                Assert.DoesNotContain(
                    new[] { "Path", "Raw", "Upload", "Screenshot", "Command" },
                    token => property.Name.Contains(
                        token,
                        StringComparison.OrdinalIgnoreCase));
                Assert.False(Forbidden(property.PropertyType));
            });
            Assert.All(
                type.GetConstructors().SelectMany(item => item.GetParameters()),
                parameter => Assert.False(Forbidden(parameter.ParameterType)));
        }
    }

    [Fact]
    public void Controller_exposes_one_read_only_plan_post()
    {
        var controller = typeof(CompanionDevelopmentController);
        Assert.Equal(
            "api/companion-development",
            controller.GetCustomAttribute<RouteAttribute>()?.Template);
        var methods = controller.GetMethods(
                BindingFlags.Public
                | BindingFlags.Instance
                | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .ToArray();
        var method = Assert.Single(methods);
        Assert.Equal("Plan", method.Name);
        Assert.Equal(
            "plan",
            Assert.Single(method.GetCustomAttributes<HttpPostAttribute>())
                .Template);
        Assert.Empty(method.GetCustomAttributes<HttpGetAttribute>());
        Assert.Empty(method.GetCustomAttributes<HttpPutAttribute>());
        Assert.Empty(method.GetCustomAttributes<HttpPatchAttribute>());
        Assert.Empty(method.GetCustomAttributes<HttpDeleteAttribute>());
    }

    [Fact]
    public void Boundary_maps_once_without_io_mutation_or_replanning()
    {
        var root = FindRepositoryRoot();
        var controller = Read(root,
            "TaiWuAPI", "Controllers", "CompanionDevelopmentController.cs");
        var mapper = Read(root,
            "TaiWuAPI", "Contracts", "CompanionDevelopment",
            "CompanionDevelopmentResponseMapper.cs");
        var contracts = Read(root,
            "TaiWuAPI", "Contracts", "CompanionDevelopment",
            "CompanionDevelopmentApiContracts.cs");
        var combined = string.Join(Environment.NewLine,
            controller,
            mapper,
            contracts);

        Assert.Equal(1, Count(controller,
            "planCompanionDevelopment.ExecuteAsync("));
        Assert.Equal(1, Count(controller,
            "CompanionDevelopmentResponseMapper.Map("));
        Assert.DoesNotContain("CompanionDevelopmentPlanner.Plan(", mapper);
        Assert.DoesNotContain("CompanionDevelopmentGapAnalyzer.Analyze(", mapper);
        Assert.DoesNotContain("BuildCompanionDevelopmentBaseline", mapper);
        Assert.DoesNotContain("FailureMessage", combined);
        Assert.DoesNotContain(
            new[]
            {
                "File.Write", "File.Open", "Directory.Create",
                "Process.", "System.Diagnostics", "DllImport", "SendInput",
                "GameData.", ".Save(", ".Delete(", ".Upload("
            },
            token => combined.Contains(token, StringComparison.Ordinal));
    }

    [Fact]
    public void Runtime_is_loopback_only_and_registers_the_planning_workflow()
    {
        var program = Read(
            FindRepositoryRoot(),
            "TaiWuAPI",
            "Program.cs");

        Assert.Contains("ListenLocalhost(", program);
        Assert.Contains("TaiWuApiPort", program);
        Assert.Contains("?? 5056", program);
        Assert.Contains("IReadCompanionDevelopmentSnapshot", program);
        Assert.Contains("ReadCompanionDevelopmentSnapshot", program);
        Assert.Contains("IPlanCompanionDevelopment", program);
        Assert.Contains("PlanCompanionDevelopment", program);
        Assert.Contains("AddJsonOptions(ApiJsonOptions.Configure)", program);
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
