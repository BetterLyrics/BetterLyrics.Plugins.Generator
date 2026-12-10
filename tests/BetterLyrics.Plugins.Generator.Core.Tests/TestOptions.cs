using BetterLyrics.Plugins.Generator.Core.Models;

namespace BetterLyrics.Plugins.Generator.Core.Tests;

internal static class TestOptions
{
    public static PluginOptions Create(string? outputRoot = null)
    {
        return new PluginOptions
        {
            Capability = PluginCapability.LyricsSource,
            Name = "MySource",
            Title = "My Source",
            Author = "Test Author",
            Description = "Searches lyrics from my service.",
            RepositoryUrl = "https://github.com/example/MySource",
            OutputRoot = outputRoot ?? NewTempRoot(),
            Pipeline = BuildPipeline.GitHubActions,
            CreateRelease = true,
            VersionStrategy = VersionStrategy.Manual,
            BaseVersion = "1.0.0",
            IncludeSampleSetting = true,
            InitializeGit = false
        };
    }

    public static string NewTempRoot()
    {
        return Path.Combine(Path.GetTempPath(), "blpw-tests", Guid.NewGuid().ToString("N"));
    }

    public static void Delete(string path)
    {
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
    }
}
