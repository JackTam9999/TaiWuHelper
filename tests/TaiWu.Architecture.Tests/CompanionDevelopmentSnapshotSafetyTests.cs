using System.Reflection;
using TaiWu.Application.CompanionCandidates;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Domain.CompanionCandidates;
using Xunit;

namespace TaiWu.Architecture.Tests;

public sealed class CompanionDevelopmentSnapshotSafetyTests
{
    private static readonly string[] ForbiddenTokens =
    [
        "File.Write",
        "File.OpenWrite",
        "File.Create",
        "File.Delete",
        "Directory.CreateDirectory",
        "SqliteConnection",
        "HttpClient",
        "Socket",
        "Process.Start",
        "Process.GetProcess",
        "DllImport",
        "SendInput",
        "Harmony",
        ".Save("
    ];

    [Fact]
    public void Development_snapshot_contracts_are_immutable_path_free_and_typed()
    {
        var types = typeof(CompanionDevelopmentSnapshot).Assembly
            .GetExportedTypes()
            .Where(type => type.Namespace
                == "TaiWu.Application.CompanionDevelopment")
            .ToArray();
        var properties = types.SelectMany(type => type.GetProperties()).ToArray();

        Assert.NotEmpty(types);
        Assert.All(properties, property => Assert.False(property.CanWrite));
        Assert.DoesNotContain(
            properties,
            property => property.Name.Contains("Path", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Command", StringComparison.OrdinalIgnoreCase)
                || property.Name.Contains("Raw", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            types.SelectMany(PublicSignatureTypes),
            type => type.Namespace?.StartsWith("GameData", StringComparison.Ordinal) == true
                || type.Namespace?.StartsWith("TaiWu.Infrastructure", StringComparison.Ordinal) == true
                || type == typeof(FileInfo)
                || type == typeof(DirectoryInfo)
                || type == typeof(Stream)
                || type == typeof(System.Diagnostics.Process)
                || type == typeof(MemberInfo)
                || type == typeof(object));
        Assert.Contains(typeof(CandidateIdentity), types.SelectMany(PublicSignatureTypes));
        Assert.Contains(typeof(CandidateProfile), types.SelectMany(PublicSignatureTypes));
        Assert.Contains(
            typeof(CandidateProfileSourceVersions),
            types.SelectMany(PublicSignatureTypes));
    }

    [Fact]
    public void Development_snapshot_reads_once_and_only_projects_existing_facts()
    {
        var root = FindRepositoryRoot();
        var workflow = File.ReadAllText(Path.Combine(
            root,
            "src",
            "TaiWu.Application",
            "CompanionDevelopment",
            "ReadCompanionDevelopmentSnapshot.cs"));
        var contracts = File.ReadAllText(Path.Combine(
            root,
            "src",
            "TaiWu.Application",
            "CompanionDevelopment",
            "CompanionDevelopmentSnapshotContracts.cs"));
        var combined = workflow + Environment.NewLine + contracts;

        Assert.Equal(1, CountOccurrences(workflow, "_snapshotReader.ReadAsync("));
        Assert.Contains("ProfileScanLimit = 512", contracts);
        Assert.Contains("profile.FindFact(identity)", contracts);
        Assert.Contains("SourceFact", contracts);
        Assert.Contains("cancellationToken.ThrowIfCancellationRequested()", workflow);
        Assert.Contains("index % CancellationBatchSize", workflow);
        Assert.DoesNotContain("new CandidateProfileFact", combined);
        Assert.DoesNotContain("GetBase", combined);
        Assert.DoesNotContain("GetCurr", combined);
        Assert.DoesNotContain("GameData.", combined);
        Assert.DoesNotContain(
            ForbiddenTokens,
            token => combined.Contains(token, StringComparison.Ordinal));
    }

    [Fact]
    public void Development_snapshot_has_no_action_or_persistence_surface()
    {
        var types = typeof(IReadCompanionDevelopmentSnapshot).Assembly
            .GetExportedTypes()
            .Where(type => type.Namespace
                == "TaiWu.Application.CompanionDevelopment")
            .ToArray();
        var methods = types.SelectMany(type => type.GetMethods(
            BindingFlags.Instance
            | BindingFlags.Static
            | BindingFlags.Public
            | BindingFlags.DeclaredOnly));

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
        Assert.Equal(
            "ExecuteAsync",
            Assert.Single(typeof(IReadCompanionDevelopmentSnapshot).GetMethods()).Name);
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

    private static int CountOccurrences(string value, string token)
    {
        var count = 0;
        var offset = 0;
        while ((offset = value.IndexOf(token, offset, StringComparison.Ordinal)) >= 0)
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
