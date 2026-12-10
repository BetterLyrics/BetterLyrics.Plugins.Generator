using System.Text.RegularExpressions;

namespace BetterLyrics.Plugins.Generator.Core.Generation;

internal static partial class TokenRenderer
{
    [GeneratedRegex(@"\{\{(?<token>[A-Za-z0-9_]+)\}\}")]
    private static partial Regex TokenPattern();

    public static string Render(string template, IReadOnlyDictionary<string, string> tokens)
    {
        return TokenPattern().Replace(template, match =>
        {
            var name = match.Groups["token"].Value;
            return tokens.TryGetValue(name, out var value)
                ? value
                : throw new InvalidOperationException($"Template token '{{{{{name}}}}}' is not defined.");
        });
    }
}
