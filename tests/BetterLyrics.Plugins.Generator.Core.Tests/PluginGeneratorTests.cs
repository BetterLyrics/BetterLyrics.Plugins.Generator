using System.Text;
using BetterLyrics.Plugins.Generator.Core.Catalog;
using BetterLyrics.Plugins.Generator.Core.Generation;
using BetterLyrics.Plugins.Generator.Core.Models;

namespace BetterLyrics.Plugins.Generator.Core.Tests;

public sealed class PluginGeneratorTests
{
    private const string PluginId = "BetterLyrics.Plugins.Source.MySource";

    [Fact]
    public void Generate_GitHubPipeline_CreatesCompleteRepository()
    {
        var options = TestOptions.Create();
        var result = new PluginGenerator().Generate(options);

        Assert.Equal(PluginId, result.PluginId);
        Assert.Equal(Path.Combine(result.RootPath, PluginId, $"{PluginId}.csproj"), result.ProjectPath);

        var paths = result.Files.Select(file => file.RelativePath).ToHashSet();
        Assert.Contains($"{PluginId}/{PluginId}.csproj", paths);
        Assert.Contains($"{PluginId}/Plugin.cs", paths);
        Assert.Contains($"{PluginId}/Config.cs", paths);
        Assert.Contains($"{PluginId}.slnx", paths);
        Assert.Contains("README.md", paths);
        Assert.Contains("LICENSE", paths);
        Assert.Contains(".gitignore", paths);
        Assert.Contains("eng/version.ps1", paths);
        Assert.Contains("eng/get-host.ps1", paths);
        Assert.Contains("eng/build.ps1", paths);
        Assert.Contains("eng/build.cmd", paths);
        Assert.Contains(".github/workflows/build.yml", paths);
        Assert.DoesNotContain(paths, path => path.Contains("Langs/"));
    }

    [Fact]
    public void Generate_LocalPipeline_OmitsWorkflow()
    {
        var options = TestOptions.Create();
        options.Pipeline = BuildPipeline.Local;
        options.CreateRelease = false;

        var result = new PluginGenerator().Generate(options);

        Assert.DoesNotContain(result.Files, file => file.RelativePath == ".github/workflows/build.yml");
        Assert.Contains(result.Files, file => file.RelativePath == "eng/build.ps1");
    }

    [Fact]
    public void Generate_EscapesProjectMetadata()
    {
        var options = TestOptions.Create();
        options.Title = "A & B \"quoted\"";
        options.Description = "Searches <lyrics> & more";
        options.Author = "A & B";

        var result = new PluginGenerator().Generate(options);
        var project = result.Files.Single(file => file.RelativePath.EndsWith(".csproj", StringComparison.Ordinal)).Content;
        var plugin = result.Files.Single(file => file.RelativePath.EndsWith("Plugin.cs", StringComparison.Ordinal)).Content;

        Assert.Contains("<Authors>A &amp; B</Authors>", project);
        Assert.Contains("<Description>Searches &lt;lyrics&gt; &amp; more</Description>", project);
        Assert.Contains("public override string Title { get; set; } = \"A & B \\\"quoted\\\"\";", plugin);
    }

    [Fact]
    public void Generate_Workflow_UsesSelectedTriggersAndRelease()
    {
        var options = TestOptions.Create();
        options.VersionStrategy = VersionStrategy.GitTag;
        var workflow = new PluginGenerator().Generate(options)
            .Files.Single(file => file.RelativePath == ".github/workflows/build.yml").Content;

        Assert.Contains("- 'v*'", workflow);
        Assert.Contains("permissions:", workflow);
        Assert.Contains("softprops/action-gh-release", workflow);
        Assert.Contains("dotnet-version: '10.x'", workflow);
        Assert.Contains("-p:BetterLyricsHostDir=\"$PWD/.host\"", workflow);
    }

    [Fact]
    public void Generate_WithoutRelease_DoesNotPublish()
    {
        var options = TestOptions.Create();
        options.CreateRelease = false;
        var workflow = new PluginGenerator().Generate(options)
            .Files.Single(file => file.RelativePath == ".github/workflows/build.yml").Content;

        Assert.DoesNotContain("softprops/action-gh-release", workflow);
        Assert.DoesNotContain("permissions:", workflow);
        Assert.DoesNotContain("inputs:", workflow);
    }

    [Fact]
    public void Generate_AllCapabilities_ImplementTheirInterface()
    {
        foreach (var info in CapabilityCatalog.All)
        {
            var options = TestOptions.Create();
            options.Capability = info.Capability;
            options.Name = $"My{info.FolderName}";

            var result = new PluginGenerator().Generate(options);
            var plugin = result.Files.Single(file => file.RelativePath.EndsWith("Plugin.cs", StringComparison.Ordinal)).Content;

            Assert.Contains($"PluginBase<Config>, {info.InterfaceName}", plugin);
            Assert.Contains($"namespace BetterLyrics.Plugins.{info.FolderName}.My{info.FolderName};", plugin);
        }
    }

    [Fact]
    public void Generate_WithoutSampleSetting_LeavesConfigEmpty()
    {
        var options = TestOptions.Create();
        options.IncludeSampleSetting = false;

        var config = new PluginGenerator().Generate(options)
            .Files.Single(file => file.RelativePath.EndsWith("Config.cs", StringComparison.Ordinal)).Content;

        Assert.DoesNotContain("[Display(", config);
        Assert.DoesNotContain("DataType", config);
    }

    [Fact]
    public void Generate_LeavesNoTemplateTokens()
    {
        var options = TestOptions.Create();
        options.VersionStrategy = VersionStrategy.Custom;
        options.CustomVersionExpression = "1.0.{run_number}";

        var result = new PluginGenerator().Generate(options);

        foreach (var file in result.Files.Where(file => file.RelativePath != ".github/workflows/build.yml"))
            Assert.DoesNotContain("{{", file.Content, StringComparison.Ordinal);
    }

    [Fact]
    public void Write_CreatesFilesWithoutBom()
    {
        var options = TestOptions.Create();
        var result = new PluginGenerator().Generate(options);

        try
        {
            PluginGenerator.Write(result);

            var pluginPath = Path.Combine(result.RootPath, PluginId, "Plugin.cs");
            Assert.True(File.Exists(pluginPath));

            var bytes = File.ReadAllBytes(pluginPath);
            Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);

            var solution = File.ReadAllText(Path.Combine(result.RootPath, $"{PluginId}.slnx"), Encoding.UTF8);
            Assert.Contains($"<Project Path=\"{PluginId}/{PluginId}.csproj\" />", solution);
        }
        finally
        {
            TestOptions.Delete(result.RootPath);
        }
    }

    [Fact]
    public void Generate_RejectsNonEmptyOutput()
    {
        var root = TestOptions.NewTempRoot();
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "existing.txt"), "keep me");

        try
        {
            var options = TestOptions.Create(root);
            Assert.Throws<InputValidationException>(() => new PluginGenerator().Generate(options));
            Assert.True(File.Exists(Path.Combine(root, "existing.txt")));
        }
        finally
        {
            TestOptions.Delete(root);
        }
    }

    [Fact]
    public void Generate_GitIgnore_ExcludesDistAndHost()
    {
        var result = new PluginGenerator().Generate(TestOptions.Create());
        var gitignore = result.Files.Single(file => file.RelativePath == ".gitignore").Content;

        Assert.Contains($"/{PluginId}/Dist/", gitignore);
        Assert.Contains("/.host/", gitignore);
    }
}
