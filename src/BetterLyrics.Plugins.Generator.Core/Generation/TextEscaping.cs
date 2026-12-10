using System.Security;

namespace BetterLyrics.Plugins.Generator.Core.Generation;

internal static class TextEscaping
{
    public static string SingleLine(string value)
    {
        return string.Join(' ', value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries));
    }

    public static string Xml(string value)
    {
        return SecurityElement.Escape(SingleLine(value)) ?? string.Empty;
    }

    public static string CSharpLiteral(string value)
    {
        return "\"" + SingleLine(value)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
    }
}
