using System.Text;
using System.Text.RegularExpressions;
using BetterLyrics.Plugins.Generator.Core.Models;

namespace BetterLyrics.Plugins.Generator.Core.Versioning;

public sealed class VersionRule(VersionStrategy strategy, string baseVersion, string customExpression)
{
    private static readonly Regex TokenPattern = new(
        @"\{(?<name>tag|run_number|short_sha|base|date:(?<format>[^}]+))\}", RegexOptions.IgnoreCase);

    private static readonly Regex SafeExpressionPattern = new(@"^[0-9A-Za-z._+{}/:-]+$");

    private static readonly Regex DateFormatPattern = new(@"^[A-Za-z0-9./:_-]+$");

    private static readonly Regex VersionPattern = new(@"^\d+(\.\d+){1,3}(-[0-9A-Za-z.-]+)?$");

    public VersionStrategy Strategy { get; } = strategy;

    public string BaseVersion { get; } = baseVersion;

    public string CustomExpression { get; } = customExpression;

    public static VersionRule From(PluginOptions options)
    {
        return new VersionRule(options.VersionStrategy, options.BaseVersion, options.CustomVersionExpression);
    }

    public string Expand(DateTime utcNow, int runNumber, string refName, string refType, string shortSha)
    {
        var tag = string.Equals(refType, "tag", StringComparison.OrdinalIgnoreCase)
            ? StripTagPrefix(refName)
            : "1.2.3";

        return TokenPattern.Replace(CustomExpression, match =>
        {
            var name = match.Groups["name"].Value;
            if (name.StartsWith("date:", StringComparison.OrdinalIgnoreCase))
                return utcNow.ToString(match.Groups["format"].Value);

            return name.ToLowerInvariant() switch
            {
                "tag" => tag,
                "run_number" => runNumber.ToString(),
                "short_sha" => shortSha,
                "base" => BaseVersion,
                _ => match.Value
            };
        });
    }

    public string Preview(DateTime utcNow, int runNumber = 42, string refName = "v1.2.3",
        string refType = "tag", string shortSha = "abc1234")
    {
        return Strategy switch
        {
            VersionStrategy.Manual => BaseVersion,
            VersionStrategy.GitTag => string.Equals(refType, "tag", StringComparison.OrdinalIgnoreCase)
                ? StripTagPrefix(refName)
                : "1.2.3",
            VersionStrategy.Calendar => utcNow.ToString("yyyy.MM.dd"),
            VersionStrategy.RunNumber => $"1.0.{runNumber}",
            VersionStrategy.Custom => Expand(utcNow, runNumber, refName, refType, shortSha),
            _ => BaseVersion
        };
    }

    /// <summary>
    /// Builds the PowerShell block that assigns <c>$version</c> inside the generated
    /// <c>eng/version.ps1</c>. The script defines <c>$tagValue</c>, <c>$RunNumber</c>,
    /// <c>$ShortSha</c> and <c>$BaseVersion</c> before this block runs.
    /// </summary>
    public string BuildPowerShellBlock()
    {
        return Strategy switch
        {
            VersionStrategy.Manual => $"$version = '{EscapeSingleQuoted(BaseVersion)}'",
            VersionStrategy.GitTag =>
                """
                if ([string]::IsNullOrWhiteSpace($tagValue)) {
                    Write-Warning 'No git tag found; using the base version from the project file.'
                    $version = $BaseVersion
                }
                else {
                    $version = $tagValue
                }
                """,
            VersionStrategy.Calendar =>
                """
                $version = (Get-Date).ToUniversalTime().ToString('yyyy.MM.dd')
                """,
            VersionStrategy.RunNumber =>
                """
                if ([string]::IsNullOrWhiteSpace($RunNumber)) {
                    Write-Warning 'GITHUB_RUN_NUMBER is not set; using the base version from the project file.'
                    $version = $BaseVersion
                }
                else {
                    $version = '1.0.' + $RunNumber
                }
                """,
            VersionStrategy.Custom => BuildCustomPowerShellBlock(),
            _ => $"$version = '{EscapeSingleQuoted(BaseVersion)}'"
        };
    }

    public static IReadOnlyList<string> ValidateCustomExpression(string expression, string baseVersion)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(expression))
        {
            errors.Add("Custom version expression is required.");
            return errors;
        }

        if (!SafeExpressionPattern.IsMatch(expression))
        {
            errors.Add("Custom version expression may only contain letters, digits, '.', '_', '+', '-', '/', ':', '{' and '}'.");
            return errors;
        }

        var tokenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tag", "run_number", "short_sha", "base"
        };

        foreach (Match match in Regex.Matches(expression, @"\{[^}]*\}"))
        {
            var name = match.Value[1..^1];
            if (name.StartsWith("date:", StringComparison.OrdinalIgnoreCase))
            {
                var format = name[5..];
                if (string.IsNullOrWhiteSpace(format))
                {
                    errors.Add("Date token needs a format, e.g. {date:yyyy.MM.dd}.");
                }
                else if (!DateFormatPattern.IsMatch(format))
                {
                    errors.Add($"Date format '{format}' contains unsupported characters.");
                }

                continue;
            }

            if (!tokenNames.Contains(name))
                errors.Add($"Unknown version token '{match.Value}'. Available tokens: {{tag}}, {{run_number}}, {{short_sha}}, {{base}}, {{date:FORMAT}}.");
        }

        var withoutTokens = Regex.Replace(expression, @"\{[^}]*\}", string.Empty);
        if (withoutTokens.Contains('{') || withoutTokens.Contains('}'))
            errors.Add("Custom version expression contains an unbalanced brace.");

        if (errors.Count == 0)
        {
            var rule = new VersionRule(VersionStrategy.Custom, baseVersion, expression);
            var preview = rule.Preview(DateTime.UtcNow);
            if (!VersionPattern.IsMatch(preview))
                errors.Add($"The expression produces '{preview}', which is not a valid version. Use a value such as 1.2.3 or 1.2.3-beta.1.");
        }

        return errors;
    }

    public static bool IsValidVersion(string value)
    {
        return VersionPattern.IsMatch(value);
    }

    private string BuildCustomPowerShellBlock()
    {
        var expression = $"$version = \"";
        expression += BuildCustomPowerShellExpression();
        var needsRunNumber = CustomExpression.Contains("{run_number}", StringComparison.OrdinalIgnoreCase);
        var needsTag = CustomExpression.Contains("{tag}", StringComparison.OrdinalIgnoreCase);

        if (!needsRunNumber && !needsTag) return expression;

        var conditions = new List<string>();
        if (needsRunNumber) conditions.Add("[string]::IsNullOrWhiteSpace($RunNumber)");
        if (needsTag) conditions.Add("[string]::IsNullOrWhiteSpace($tagValue)");

        var block = new StringBuilder();
        block.AppendLine($"if ({string.Join(" -or ", conditions)}) {{");
        block.AppendLine("    Write-Warning 'Version data is unavailable locally; using the base version from the project file.'");
        block.AppendLine("    $version = $BaseVersion");
        block.AppendLine("}");
        block.AppendLine("else {");
        block.AppendLine("    " + expression);
        block.AppendLine("}");
        return block.ToString().TrimEnd();
    }

    private string BuildCustomPowerShellExpression()
    {
        var builder = new StringBuilder();
        var position = 0;

        foreach (Match match in TokenPattern.Matches(CustomExpression))
        {
            builder.Append(EscapeDoubleQuoted(CustomExpression[position..match.Index]));

            var name = match.Groups["name"].Value;
            if (name.StartsWith("date:", StringComparison.OrdinalIgnoreCase))
            {
                var format = match.Groups["format"].Value;
                builder.Append("$((Get-Date).ToUniversalTime().ToString('").Append(format).Append("'))");
            }
            else
            {
                builder.Append(name.ToLowerInvariant() switch
                {
                    "tag" => "$tagValue",
                    "run_number" => "$RunNumber",
                    "short_sha" => "$ShortSha",
                    "base" => "$BaseVersion",
                    _ => match.Value
                });
            }

            position = match.Index + match.Length;
        }

        builder.Append(EscapeDoubleQuoted(CustomExpression[position..])).Append('"');
        return builder.ToString();
    }

    private static string StripTagPrefix(string value)
    {
        return value.StartsWith('v') ? value[1..] : value;
    }

    private static string EscapeSingleQuoted(string value)
    {
        return value.Replace("'", "''");
    }

    private static string EscapeDoubleQuoted(string value)
    {
        return value.Replace("`", "``").Replace("\"", "`\"").Replace("$", "`$");
    }
}
