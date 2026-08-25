using System.Security.Cryptography;
using System.Text;

namespace TaiWu.Domain.CompanionDevelopment;

internal static class CompanionDevelopmentText
{
    public static string Stable(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "A stable companion-development identity cannot be blank.",
                parameterName);
        }

        var normalized = value.Trim();
        if (normalized.Length > 160
            || normalized.IndexOfAny(['|', '/', '\\', '\r', '\n']) >= 0)
        {
            throw new ArgumentException(
                "A stable companion-development identity cannot contain delimiters, paths, or line breaks.",
                parameterName);
        }

        return normalized;
    }

    public static string Token(string value, string parameterName)
    {
        var normalized = Stable(value, parameterName);
        if (normalized.Any(character =>
                character is not (>= 'A' and <= 'Z')
                and not (>= '0' and <= '9')
                and not '_'
                and not '-'
                and not '.'
                and not '+'
                and not ':'))
        {
            throw new ArgumentException(
                "A companion-development token must use invariant identifier characters only.",
                parameterName);
        }

        return normalized;
    }

    public static string EnumKey<T>(T value) where T : struct, Enum =>
        Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture)
            .ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static string Number(int value) => value.ToString(
        System.Globalization.CultureInfo.InvariantCulture);

    public static string Fingerprint(string canonical) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
}
