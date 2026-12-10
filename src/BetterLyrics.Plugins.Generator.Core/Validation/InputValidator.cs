using System.Text.RegularExpressions;
using BetterLyrics.Plugins.Generator.Core.Catalog;
using BetterLyrics.Plugins.Generator.Core.Models;
using BetterLyrics.Plugins.Generator.Core.Versioning;

namespace BetterLyrics.Plugins.Generator.Core.Validation;

public static partial class InputValidator
{
    private static readonly HashSet<string> ReservedNames = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class",
        "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event",
        "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if",
        "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null",
        "object", "operator", "out", "override", "params", "private", "protected", "public", "readonly",
        "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct",
        "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe",
        "ushort", "using", "virtual", "void", "volatile", "while"
    };

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9]*$")]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"^\d+(\.\d+){1,3}(-[0-9A-Za-z.-]+)?$")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"^(https?://)?(www\.)?github\.com/([A-Za-z0-9_.-]+)/([A-Za-z0-9_.-]+?)(\.git)?/?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex GitHubUrlPattern();

    public static IReadOnlyList<string> Validate(PluginOptions options)
    {
        var errors = new List<string>();

        AddIfNotNull(errors, ValidateName(options.Name));
        AddIfNotNull(errors, ValidateTitle(options.Title));
        AddIfNotNull(errors, ValidateAuthor(options.Author));
        AddIfNotNull(errors, ValidateDescription(options.Description));
        AddIfNotNull(errors, ValidateRepositoryUrl(options.RepositoryUrl));
        AddIfNotNull(errors, ValidateBaseVersion(options.BaseVersion));

        if (options.VersionStrategy == VersionStrategy.Custom)
            errors.AddRange(VersionRule.ValidateCustomExpression(options.CustomVersionExpression, options.BaseVersion));

        if (string.IsNullOrWhiteSpace(options.SdkVersion) || string.IsNullOrWhiteSpace(options.DevToolsVersion))
            errors.Add("Package versions are required.");

        AddIfNotNull(errors, ValidateOutputPath(options.OutputRoot));

        return errors;
    }

    public static string? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "Plugin name is required.";
        if (name.Length is < 2 or > 40) return "Plugin name must be between 2 and 40 characters.";
        if (!NamePattern().IsMatch(name))
            return "Plugin name must be PascalCase letters and digits, starting with a letter.";
        if (ReservedNames.Contains(name))
            return $"'{name}' is a C# keyword; choose another plugin name.";
        return null;
    }

    public static string? ValidateTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return "Display title is required.";
        if (title.Length > 80) return "Display title must be 80 characters or fewer.";
        return null;
    }

    public static string? ValidateAuthor(string? author)
    {
        return string.IsNullOrWhiteSpace(author) ? "Author is required." : null;
    }

    public static string? ValidateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return "Description is required.";
        if (description.Length > 200) return "Description must be 200 characters or fewer.";
        return null;
    }

    public static string? ValidateRepositoryUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        return NormalizeRepositoryUrl(url) == null
            ? "Repository URL must be a GitHub repository such as https://github.com/owner/repo."
            : null;
    }

    public static string? ValidateBaseVersion(string? version)
    {
        return version != null && VersionPattern().IsMatch(version)
            ? null
            : $"Base version '{version}' is not a valid version (use e.g. 1.0.0).";
    }

    public static string? ValidateOutputPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "Output folder is required.";

        string root;
        try
        {
            root = GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return $"Output folder '{path}' is not a valid path.";
        }

        try
        {
            if (File.Exists(root)) return $"Output path '{root}' is a file; choose a folder.";
            if (Directory.Exists(root) && Directory.EnumerateFileSystemEntries(root).Any())
                return $"Output folder '{root}' is not empty; choose a new or empty folder.";
        }
        catch (UnauthorizedAccessException)
        {
            return $"Output folder '{root}' is not accessible.";
        }

        return null;
    }

    public static string GetFullPath(string path)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    public static string GetPluginId(PluginOptions options)
    {
        return $"BetterLyrics.Plugins.{CapabilityCatalog.Get(options.Capability).FolderName}.{options.Name}";
    }

    /// <summary>
    /// Returns a normalized <c>https://github.com/owner/repo</c> URL, or <c>null</c> when the value
    /// is not a GitHub repository reference.
    /// </summary>
    public static string? NormalizeRepositoryUrl(string value)
    {
        var match = GitHubUrlPattern().Match(value.Trim());
        if (!match.Success) return null;

        var owner = match.Groups[3].Value;
        var repo = match.Groups[4].Value.TrimEnd('/');
        return $"https://github.com/{owner}/{repo}";
    }

    private static void AddIfNotNull(List<string> errors, string? error)
    {
        if (error != null) errors.Add(error);
    }
}
