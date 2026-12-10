using System.Text;
using BetterLyrics.Plugins.Generator.Core.Catalog;
using BetterLyrics.Plugins.Generator.Core.Models;
using BetterLyrics.Plugins.Generator.Core.Validation;
using BetterLyrics.Plugins.Generator.Core.Versioning;

namespace BetterLyrics.Plugins.Generator.Core.Generation;

public sealed class PluginGenerator
{
    private const string ApiSettingMembers = """
            [Display(Name = "API key", Description = "Rename or remove this sample setting.")]
            [DataType(DataType.Password)]
            public string ApiKey
            {
                get => Get(string.Empty);
                set => Set(value);
            }
        """;

    private const string SwitchSettingMembers = """
            [Display(Name = "Example option", Description = "Rename or remove this sample setting.")]
            public bool ExampleOption
            {
                get => Get(true);
                set => Set(value);
            }
        """;

    public GenerationResult Generate(PluginOptions options)
    {
        var errors = InputValidator.Validate(options);
        if (errors.Count > 0) throw new InputValidationException(errors);

        var capability = CapabilityCatalog.Get(options.Capability);
        var pluginId = InputValidator.GetPluginId(options);
        var rootPath = InputValidator.GetFullPath(options.OutputRoot);
        var repositoryUrl = string.IsNullOrWhiteSpace(options.RepositoryUrl)
            ? string.Empty
            : InputValidator.NormalizeRepositoryUrl(options.RepositoryUrl) ?? string.Empty;

        var rule = VersionRule.From(options);
        var projectVersion = options.VersionStrategy == VersionStrategy.Calendar
            ? rule.Preview(DateTime.UtcNow)
            : options.BaseVersion;

        var files = new List<GeneratedFile>
        {
            new()
            {
                RelativePath = $"{pluginId}/{pluginId}.csproj",
                Content = RenderProject(options, pluginId, repositoryUrl, projectVersion)
            },
            new()
            {
                RelativePath = $"{pluginId}/Plugin.cs",
                Content = RenderPlugin(capability, pluginId, options.Title)
            },
            new()
            {
                RelativePath = $"{pluginId}/Config.cs",
                Content = RenderConfig(capability, pluginId, options.IncludeSampleSetting)
            },
            new()
            {
                RelativePath = $"{pluginId}.slnx",
                Content = TokenRenderer.Render(TemplateStore.Load("solution.slnx.tpl"), new Dictionary<string, string>
                {
                    ["PluginId"] = pluginId
                })
            },
            new()
            {
                RelativePath = "README.md",
                Content = ReadmeGenerator.Generate(options, capability, pluginId)
            },
            new()
            {
                RelativePath = "eng/version.ps1",
                Content = RenderVersionScript(rule, options)
            },
            new()
            {
                RelativePath = "eng/get-host.ps1",
                Content = TemplateStore.Load("get-host.ps1.tpl")
            },
            new()
            {
                RelativePath = "eng/build.ps1",
                Content = TokenRenderer.Render(TemplateStore.Load("build.ps1.tpl"), new Dictionary<string, string>
                {
                    ["PluginId"] = pluginId
                })
            },
            new()
            {
                RelativePath = "eng/build.cmd",
                Content = TemplateStore.Load("build.cmd.tpl")
            },
            new()
            {
                RelativePath = ".gitignore",
                Content = RenderGitIgnore(pluginId)
            },
            new()
            {
                RelativePath = "LICENSE",
                Content = TemplateStore.Load("LICENSE")
            }
        };

        if (options.Pipeline == BuildPipeline.GitHubActions)
        {
            files.Add(new GeneratedFile
            {
                RelativePath = ".github/workflows/build.yml",
                Content = WorkflowGenerator.Generate(options, pluginId)
            });
        }

        return new GenerationResult
        {
            RootPath = rootPath,
            PluginId = pluginId,
            ProjectPath = Path.Combine(rootPath, pluginId, $"{pluginId}.csproj"),
            Files = files
        };
    }

    public static void Write(GenerationResult result)
    {
        foreach (var file in result.Files)
        {
            var path = Path.Combine(result.RootPath, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(path, file.Content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
    }

    private static string RenderProject(PluginOptions options, string pluginId, string repositoryUrl,
        string projectVersion)
    {
        var repositoryUrlXml = string.IsNullOrEmpty(repositoryUrl)
            ? string.Empty
            : $"\n\t\t<RepositoryUrl>{TextEscaping.Xml(repositoryUrl)}</RepositoryUrl>";

        return TokenRenderer.Render(TemplateStore.Load("plugin.csproj.tpl"), new Dictionary<string, string>
        {
            ["Version"] = TextEscaping.Xml(projectVersion),
            ["AuthorsXml"] = TextEscaping.Xml(options.Author),
            ["Year"] = DateTime.UtcNow.Year.ToString(),
            ["DescriptionXml"] = TextEscaping.Xml(options.Description),
            ["RepositoryUrlXml"] = repositoryUrlXml,
            ["DevToolsVersion"] = TextEscaping.Xml(options.DevToolsVersion),
            ["SdkVersion"] = TextEscaping.Xml(options.SdkVersion),
            ["PluginId"] = pluginId
        });
    }

    private static string RenderPlugin(CapabilityInfo capability, string pluginId, string title)
    {
        var template = capability.Capability switch
        {
            PluginCapability.LyricsSource => "plugin.source.tpl",
            PluginCapability.Translator => "plugin.translator.tpl",
            PluginCapability.Transliterator => "plugin.transliterator.tpl",
            PluginCapability.PostProcessor => "plugin.postprocessor.tpl",
            PluginCapability.AiService => "plugin.aiservice.tpl",
            _ => throw new ArgumentOutOfRangeException(nameof(capability.Capability))
        };

        return TokenRenderer.Render(TemplateStore.Load(template), new Dictionary<string, string>
        {
            ["Namespace"] = pluginId,
            ["TitleLiteral"] = TextEscaping.CSharpLiteral(title)
        });
    }

    private static string RenderConfig(CapabilityInfo capability, string pluginId, bool includeSampleSetting)
    {
        var members = includeSampleSetting
            ? capability.SampleSetting switch
            {
                "api" => ApiSettingMembers,
                "switch" => SwitchSettingMembers,
                _ => string.Empty
            }
            : "    // Add [Display] properties here to expose settings in the plugin UI.";

        return TokenRenderer.Render(TemplateStore.Load("config.tpl"), new Dictionary<string, string>
        {
            ["Namespace"] = pluginId,
            ["UsingDataAnnotations"] = includeSampleSetting ? "using System.ComponentModel.DataAnnotations;\n" : string.Empty,
            ["ConfigMembers"] = members
        });
    }

    private static string RenderVersionScript(VersionRule rule, PluginOptions options)
    {
        var comment = options.VersionStrategy switch
        {
            VersionStrategy.Manual => "manual: change the version in the project file",
            VersionStrategy.GitTag => "git tag: v1.2.3 -> 1.2.3",
            VersionStrategy.Calendar => "calendar: UTC yyyy.MM.dd",
            VersionStrategy.RunNumber => "GitHub Actions run number: 1.0.<run>",
            VersionStrategy.Custom => $"custom: {options.CustomVersionExpression}",
            _ => string.Empty
        };

        return TokenRenderer.Render(TemplateStore.Load("version.ps1.tpl"), new Dictionary<string, string>
        {
            ["BaseVersion"] = options.BaseVersion.Replace("'", "''", StringComparison.Ordinal),
            ["StrategyBlock"] = rule.BuildPowerShellBlock(),
            ["StrategyComment"] = comment
        });
    }

    private static string RenderGitIgnore(string pluginId)
    {
        var builder = new StringBuilder(TemplateStore.Load("gitignore.tpl"));
        builder.AppendLine();
        builder.AppendLine("# Generated by BetterLyrics.Plugins.Generator");
        builder.AppendLine($"/{pluginId}/Dist/");
        builder.AppendLine("/.host/");
        return builder.ToString();
    }
}

public sealed class InputValidationException(IReadOnlyList<string> errors)
    : Exception("Plugin options are invalid:\n- " + string.Join("\n- ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
