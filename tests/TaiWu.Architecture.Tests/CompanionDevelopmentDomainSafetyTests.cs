using System.Reflection;
using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Architecture.Tests;

public sealed class CompanionDevelopmentDomainSafetyTests
{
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
}
