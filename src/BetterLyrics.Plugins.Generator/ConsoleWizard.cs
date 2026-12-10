using System.Text.RegularExpressions;
using BetterLyrics.Plugins.Generator.Core.Catalog;
using BetterLyrics.Plugins.Generator.Core.Generation;
using BetterLyrics.Plugins.Generator.Core.Models;
using BetterLyrics.Plugins.Generator.Core.Validation;
using BetterLyrics.Plugins.Generator.Core.Versioning;
using Spectre.Console;

namespace BetterLyrics.Plugins.Generator;

internal sealed partial class ConsoleWizard(CliArguments arguments)
{
    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex PascalCaseSplitter();

    public PluginOptions Collect()
    {
        WriteBanner();

        var capability = ResolveCapability();
        var info = CapabilityCatalog.Get(capability);
        var name = ResolveName(info);
        var title = ResolveTitle(name);
        var repositoryUrl = ResolveRepository();
        var description = ResolveDescription(info);
        var pipeline = ResolvePipeline();
        var createRelease = pipeline == BuildPipeline.GitHubActions && ResolveCreateRelease();
        var versionStrategy = ResolveVersionStrategy();
        var baseVersion = ResolveBaseVersion(versionStrategy);
        var customExpression = versionStrategy == VersionStrategy.Custom
            ? ResolveCustomExpression(baseVersion)
            : string.Empty;

        var options = new PluginOptions
        {
            Capability = capability,
            Name = name,
            Title = title,
            Author = ResolveAuthor(),
            Description = description,
            RepositoryUrl = repositoryUrl,
            Pipeline = pipeline,
            CreateRelease = createRelease,
            VersionStrategy = versionStrategy,
            BaseVersion = baseVersion,
            CustomVersionExpression = customExpression,
            IncludeSampleSetting = ResolveIncludeSample(),
            InitializeGit = ResolveInitializeGit()
        };

        options.OutputRoot = ResolveOutput(InputValidator.GetPluginId(options));
        options.OpenInVisualStudio = ResolveOpenInVisualStudio();

        var errors = InputValidator.Validate(options);
        if (errors.Count > 0) throw new InputValidationException(errors);

        return options;
    }

    private static void WriteBanner()
    {
        AnsiConsole.Write(new Rule("[bold blue]BetterLyrics plugin generator[/]").LeftJustified());
        AnsiConsole.MarkupLine("[grey]Generates a ready-to-build plugin repository with CI, versioning and packaging.[/]");
        AnsiConsole.WriteLine();
    }

    private PluginCapability ResolveCapability()
    {
        if (!string.IsNullOrWhiteSpace(arguments.Capability))
        {
            var info = CapabilityCatalog.FindByCliName(arguments.Capability)
                       ?? throw new ArgumentException(
                           $"Unknown capability '{arguments.Capability}'. Use source, translation, transliteration, postprocessor or ai.");
            return info.Capability;
        }

        if (arguments.Yes) return PluginCapability.LyricsSource;

        var selected = AnsiConsole.Prompt(
            new SelectionPrompt<CapabilityInfo>()
                .Title("What kind of plugin do you want to create?")
                .PageSize(10)
                .UseConverter(info =>
                    $"{info.DisplayName} [grey]- {Markup.Escape(info.Summary)} ({info.InterfaceName})[/]")
                .AddChoices(CapabilityCatalog.All));

        return selected.Capability;
    }

    private string ResolveName(CapabilityInfo info)
    {
        if (arguments.Name != null)
        {
            EnsureValid(InputValidator.ValidateName(arguments.Name));
            return arguments.Name;
        }

        if (arguments.Yes) return info.DefaultName;

        var prompt = new TextPrompt<string>(
                $"Plugin name [grey](id: BetterLyrics.Plugins.{info.FolderName}.<name>)[/]:")
            .DefaultValue(info.DefaultName)
            .PromptStyle("green")
            .Validate(value =>
            {
                var error = InputValidator.ValidateName(value);
                return error == null ? ValidationResult.Success() : ValidationResult.Error(error);
            });

        return AnsiConsole.Prompt(prompt);
    }

    private string ResolveTitle(string name)
    {
        if (arguments.Title != null)
        {
            EnsureValid(InputValidator.ValidateTitle(arguments.Title));
            return arguments.Title;
        }

        var suggested = string.Join(' ', PascalCaseSplitter().Split(name))
            .Replace(" Ai ", " AI ", StringComparison.Ordinal);
        if (suggested.StartsWith("Ai ", StringComparison.Ordinal)) suggested = "AI " + suggested[3..];
        if (arguments.Yes) return suggested;

        return AnsiConsole.Prompt(
            new TextPrompt<string>("Display title [grey](shown in the plugin list)[/]:")
                .DefaultValue(suggested)
                .PromptStyle("green")
                .Validate(value =>
                {
                    var error = InputValidator.ValidateTitle(value);
                    return error == null ? ValidationResult.Success() : ValidationResult.Error(error);
                }));
    }

    private string ResolveAuthor()
    {
        if (arguments.Author != null)
        {
            EnsureValid(InputValidator.ValidateAuthor(arguments.Author));
            return arguments.Author;
        }

        var suggested = ProjectLauncher.GetGlobalUserName() ?? Environment.UserName;
        if (arguments.Yes) return suggested;

        return AnsiConsole.Prompt(
            new TextPrompt<string>("Author:")
                .DefaultValue(suggested)
                .PromptStyle("green")
                .Validate(value =>
                {
                    var error = InputValidator.ValidateAuthor(value);
                    return error == null ? ValidationResult.Success() : ValidationResult.Error(error);
                }));
    }

    private string ResolveRepository()
    {
        if (arguments.RepositoryUrl != null)
        {
            EnsureValid(InputValidator.ValidateRepositoryUrl(arguments.RepositoryUrl));
            return InputValidator.NormalizeRepositoryUrl(arguments.RepositoryUrl) ?? string.Empty;
        }

        if (arguments.Yes) return string.Empty;

        var hint = ProjectLauncher.DetectGitHubRepository(Environment.CurrentDirectory) ?? string.Empty;
        var value = AnsiConsole.Prompt(
            new TextPrompt<string>("GitHub repository [grey](optional, Enter to skip)[/]:")
                .DefaultValue(hint)
                .AllowEmpty()
                .PromptStyle("green")
                .Validate(input =>
                {
                    var error = InputValidator.ValidateRepositoryUrl(input);
                    return error == null ? ValidationResult.Success() : ValidationResult.Error(error);
                }));

        return InputValidator.NormalizeRepositoryUrl(value) ?? string.Empty;
    }

    private string ResolveDescription(CapabilityInfo info)
    {
        if (arguments.Description != null)
        {
            EnsureValid(InputValidator.ValidateDescription(arguments.Description));
            return arguments.Description;
        }

        if (arguments.Yes) return info.DefaultDescription;

        return AnsiConsole.Prompt(
            new TextPrompt<string>("Short description [grey](shown in the plugin list)[/]:")
                .DefaultValue(info.DefaultDescription)
                .PromptStyle("green")
                .Validate(value =>
                {
                    var error = InputValidator.ValidateDescription(value);
                    return error == null ? ValidationResult.Success() : ValidationResult.Error(error);
                }));
    }

    private BuildPipeline ResolvePipeline()
    {
        if (!string.IsNullOrWhiteSpace(arguments.Pipeline))
            return ParsePipeline(arguments.Pipeline);

        if (arguments.Yes) return BuildPipeline.GitHubActions;

        return AnsiConsole.Prompt(
            new SelectionPrompt<BuildPipeline>()
                .Title("How should the plugin be built?")
                .UseConverter(pipeline => pipeline switch
                {
                    BuildPipeline.GitHubActions =>
                        "GitHub Actions + local build scripts [grey](recommended)[/]",
                    _ => "Local build scripts only"
                })
                .AddChoices(BuildPipeline.GitHubActions, BuildPipeline.Local));
    }

    private bool ResolveCreateRelease()
    {
        return arguments.CreateRelease ?? (arguments.Yes ||
                                          AnsiConsole.Confirm(
                                              "Create a GitHub release when a tag is pushed or a release build is dispatched?",
                                              true));
    }

    private VersionStrategy ResolveVersionStrategy()
    {
        if (!string.IsNullOrWhiteSpace(arguments.VersionStrategy))
            return ParseVersionStrategy(arguments.VersionStrategy);

        if (arguments.Yes) return VersionStrategy.Manual;

        return AnsiConsole.Prompt(
            new SelectionPrompt<VersionStrategy>()
                .Title("How should versions be assigned?")
                .UseConverter(strategy => strategy switch
                {
                    VersionStrategy.Manual => "Manual [grey]- edit <Version> in the project file (e.g. 1.0.0)[/]",
                    VersionStrategy.GitTag => "Git tag [grey]- v1.2.3 becomes 1.2.3[/]",
                    VersionStrategy.Calendar => "Calendar [grey]- UTC date, e.g. 2026.12.10[/]",
                    VersionStrategy.RunNumber => "Build number [grey]- 1.0.<workflow run number>[/]",
                    _ => "Custom [grey]- token expression, e.g. 1.0.{run_number}[/]"
                })
                .AddChoices(VersionStrategy.Manual, VersionStrategy.GitTag, VersionStrategy.Calendar,
                    VersionStrategy.RunNumber, VersionStrategy.Custom));
    }

    private string ResolveBaseVersion(VersionStrategy strategy)
    {
        if (arguments.BaseVersion != null)
        {
            EnsureValid(InputValidator.ValidateBaseVersion(arguments.BaseVersion));
            return arguments.BaseVersion;
        }

        if (arguments.Yes || strategy != VersionStrategy.Manual) return "1.0.0";

        return AnsiConsole.Prompt(
            new TextPrompt<string>("Initial version:")
                .DefaultValue("1.0.0")
                .PromptStyle("green")
                .Validate(value =>
                {
                    var error = InputValidator.ValidateBaseVersion(value);
                    return error == null ? ValidationResult.Success() : ValidationResult.Error(error);
                }));
    }

    private string ResolveCustomExpression(string baseVersion)
    {
        if (!string.IsNullOrWhiteSpace(arguments.CustomVersion))
        {
            var errors = VersionRule.ValidateCustomExpression(arguments.CustomVersion, baseVersion);
            if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors));
            return arguments.CustomVersion;
        }

        if (arguments.Yes) return "1.0.{run_number}";

        AnsiConsole.MarkupLine(
            "[grey]Tokens: {tag}, {run_number}, {short_sha}, {base}, {date:yyyy.MM.dd}[/]");

        while (true)
        {
            var expression = AnsiConsole.Prompt(
                new TextPrompt<string>("Version expression:")
                    .DefaultValue("1.0.{run_number}")
                    .PromptStyle("green"));

            var errors = VersionRule.ValidateCustomExpression(expression, baseVersion);
            if (errors.Count > 0)
            {
                foreach (var error in errors) AnsiConsole.MarkupLine($"[red]{Markup.Escape(error)}[/]");
                continue;
            }

            var rule = new VersionRule(VersionStrategy.Custom, baseVersion, expression);
            AnsiConsole.MarkupLine(
                $"Preview: [green]{Markup.Escape(rule.Preview(DateTime.UtcNow))}[/] [grey](tag v1.2.3, run 42)[/]");
            return expression;
        }
    }

    private string ResolveOutput(string pluginId)
    {
        var suggested = Path.Combine(Environment.CurrentDirectory, pluginId);

        if (arguments.Output != null)
        {
            EnsureValid(InputValidator.ValidateOutputPath(arguments.Output));
            return InputValidator.GetFullPath(arguments.Output);
        }

        if (arguments.Yes)
        {
            EnsureValid(InputValidator.ValidateOutputPath(suggested));
            return InputValidator.GetFullPath(suggested);
        }

        var value = AnsiConsole.Prompt(
            new TextPrompt<string>("Output folder:")
                .DefaultValue(suggested)
                .PromptStyle("green")
                .Validate(input =>
                {
                    var error = InputValidator.ValidateOutputPath(input);
                    return error == null ? ValidationResult.Success() : ValidationResult.Error(error);
                }));

        return InputValidator.GetFullPath(value);
    }

    private bool ResolveIncludeSample()
    {
        return arguments.IncludeSample ?? (arguments.Yes ||
                                           AnsiConsole.Confirm(
                                               "Include a sample setting in Config.cs?", true));
    }

    private bool ResolveInitializeGit()
    {
        if (!ProjectLauncher.IsGitAvailable())
        {
            if (arguments.InitializeGit == true)
                AnsiConsole.MarkupLine("[yellow]git was not found; skipping repository initialization.[/]");
            return false;
        }

        return arguments.InitializeGit ?? (arguments.Yes ||
                                           AnsiConsole.Confirm("Initialize a git repository on main?", true));
    }

    private bool ResolveOpenInVisualStudio()
    {
        var visualStudio = ProjectLauncher.FindVisualStudio();
        if (visualStudio == null) return false;

        return arguments.OpenInVisualStudio ?? (!arguments.Yes &&
                                                AnsiConsole.Confirm(
                                                    "Open the solution in Visual Studio when finished?", true));
    }

    private static BuildPipeline ParsePipeline(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "github" or "github-actions" or "actions" or "gh" => BuildPipeline.GitHubActions,
            "local" or "none" => BuildPipeline.Local,
            _ => throw new ArgumentException(
                $"Unknown pipeline '{value}'. Use github or local.")
        };
    }

    private static VersionStrategy ParseVersionStrategy(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "manual" => VersionStrategy.Manual,
            "tag" or "git-tag" or "gittag" => VersionStrategy.GitTag,
            "calendar" or "date" or "calver" => VersionStrategy.Calendar,
            "run" or "run-number" or "runnumber" or "build" => VersionStrategy.RunNumber,
            "custom" => VersionStrategy.Custom,
            _ => throw new ArgumentException(
                $"Unknown version strategy '{value}'. Use manual, tag, calendar, run or custom.")
        };
    }

    private static void EnsureValid(string? error)
    {
        if (error != null) throw new ArgumentException(error);
    }
}
