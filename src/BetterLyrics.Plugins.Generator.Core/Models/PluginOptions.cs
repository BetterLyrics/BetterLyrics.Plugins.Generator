namespace BetterLyrics.Plugins.Generator.Core.Models;

public sealed class PluginOptions
{
    public PluginCapability Capability { get; set; } = PluginCapability.LyricsSource;

    /// <summary>Last id segment, e.g. <c>MySource</c>.</summary>
    public string Name { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string RepositoryUrl { get; set; } = string.Empty;

    /// <summary>Root folder of the generated repository.</summary>
    public string OutputRoot { get; set; } = string.Empty;

    public BuildPipeline Pipeline { get; set; } = BuildPipeline.GitHubActions;

    /// <summary>Create a GitHub release when a tag is pushed or a release build is dispatched.</summary>
    public bool CreateRelease { get; set; } = true;

    public VersionStrategy VersionStrategy { get; set; } = VersionStrategy.Manual;

    public string BaseVersion { get; set; } = "1.0.0";

    public string CustomVersionExpression { get; set; } = string.Empty;

    public bool IncludeSampleSetting { get; set; } = true;

    public bool InitializeGit { get; set; } = true;

    /// <summary>Open the generated solution in Visual Studio after writing the files.</summary>
    public bool OpenInVisualStudio { get; set; }

    public string SdkVersion { get; set; } = PackageVersions.Sdk;

    public string DevToolsVersion { get; set; } = PackageVersions.DevTools;
}

public static class PackageVersions
{
    public const string Sdk = "1.1.0";
    public const string DevTools = "1.0.4";
}
