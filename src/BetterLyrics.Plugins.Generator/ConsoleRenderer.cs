using BetterLyrics.Plugins.Generator.Core.Catalog;
using BetterLyrics.Plugins.Generator.Core.Models;
using BetterLyrics.Plugins.Generator.Core.Validation;
using BetterLyrics.Plugins.Generator.Core.Versioning;
using Spectre.Console;

namespace BetterLyrics.Plugins.Generator;

internal static class ConsoleRenderer
{
    public static bool ConfirmPlan(PluginOptions options, GenerationResult result)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[bold]{Markup.Escape(result.PluginId)}[/]");

        var rule = VersionRule.From(options);
        var table = new Table()
            .Border(TableBorder.None)
            .HideHeaders()
            .AddColumn(new TableColumn(string.Empty).PadRight(2))
            .AddColumn(new TableColumn(string.Empty));

        table.AddRow(new Markup("[grey]Capability[/]"),
            new Markup(Markup.Escape(CapabilityCatalog.Get(options.Capability).DisplayName)));
        table.AddRow(new Markup("[grey]Build[/]"), new Markup(DescribePipeline(options)));
        var previewPrefix = options.VersionStrategy is VersionStrategy.GitTag
            or VersionStrategy.RunNumber or VersionStrategy.Custom
            ? "e.g. "
            : string.Empty;

        table.AddRow(new Markup("[grey]Version[/]"),
            new Markup(Markup.Escape(
                $"{previewPrefix}{rule.Preview(DateTime.UtcNow)} ({DescribeVersionRule(options.VersionStrategy)})")));
        table.AddRow(new Markup("[grey]Repository[/]"),
            new Markup(options.RepositoryUrl.Length == 0 ? "[grey]not set[/]" : Markup.Escape(options.RepositoryUrl)));
        table.AddRow(new Markup("[grey]Output[/]"), new Markup(Markup.Escape(result.RootPath)));
        table.AddRow(new Markup("[grey]Files[/]"), new Markup($"{result.Files.Count}"));

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
        AnsiConsole.Write(RenderFileTree(result));
        AnsiConsole.WriteLine();

        return AnsiConsole.Confirm("Create these files?", true);
    }

    public static void ShowSuccess(PluginOptions options, GenerationResult result, string? gitWarning)
    {
        AnsiConsole.WriteLine();

        var lines = new List<string>
        {
            $"[green]Created[/] {Markup.Escape(result.PluginId)}",
            string.Empty,
            $"[grey]cd[/] \"{Markup.Escape(result.RootPath)}\"",
            "[grey]eng\\build.cmd[/]"
        };

        var panel = new Panel(new Markup(string.Join('\n', lines)))
            .Header("[bold green]Plugin ready[/]")
            .Border(BoxBorder.Rounded)
            .Expand();

        AnsiConsole.Write(panel);

        if (gitWarning != null)
        {
            AnsiConsole.MarkupLine($"[yellow]Git setup skipped: {Markup.Escape(gitWarning)}[/]");
        }
        else if (options.InitializeGit)
        {
            AnsiConsole.MarkupLine("[grey]Initialized a git repository on branch[/] [bold]main[/].");
            if (!string.IsNullOrWhiteSpace(options.RepositoryUrl))
                AnsiConsole.MarkupLine($"[grey]Added[/] [bold]origin[/] [grey]->[/] {Markup.Escape(options.RepositoryUrl)}");
        }

        if (options.Pipeline == BuildPipeline.GitHubActions)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine(
                "[grey]Push the repository to GitHub;[/] [bold].github/workflows/build.yml[/] [grey]builds the plugin.[/]");

            if (options.CreateRelease)
            {
                if (options.VersionStrategy == VersionStrategy.GitTag)
                    AnsiConsole.MarkupLine("[grey]Release:[/] [bold]git tag v1.2.3[/] [grey]and push the tag.[/]");
                else
                    AnsiConsole.MarkupLine(
                        "[grey]Release: run the workflow manually and check[/] [bold]Create a GitHub release[/][grey].[/]");
            }
        }

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine(
            $"[grey]Install the resulting[/] [bold].blp[/] [grey]from the BetterLyrics plugin settings page.[/]");
    }

    public static void PrintValidationErrors(IReadOnlyList<string> errors)
    {
        AnsiConsole.WriteLine();
        foreach (var error in errors) AnsiConsole.MarkupLine($"[red]{Markup.Escape(error)}[/]");
    }

    private static Tree RenderFileTree(GenerationResult result)
    {
        var tree = new Tree($"[grey]{Markup.Escape(result.RootPath)}[/]");

        foreach (var group in result.Files
                     .GroupBy(file => TopFolder(file.RelativePath))
                     .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (group.Key.Length == 0)
            {
                foreach (var file in group.OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase))
                    tree.AddNode($"[white]{Markup.Escape(file.RelativePath)}[/]");
                continue;
            }

            var folder = tree.AddNode($"[blue]{Markup.Escape(group.Key)}[/]");
            foreach (var file in group.OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase))
            {
                var label = file.RelativePath[(group.Key.Length + 1)..];
                folder.AddNode($"[white]{Markup.Escape(label)}[/]");
            }
        }

        return tree;
    }

    private static string TopFolder(string relativePath)
    {
        var index = relativePath.IndexOf('/');
        return index < 0 ? string.Empty : relativePath[..index];
    }

    private static string DescribePipeline(PluginOptions options)
    {
        return options.Pipeline == BuildPipeline.Local
            ? "Local build scripts"
            : options.CreateRelease
                ? "GitHub Actions (releases on tag or manual dispatch)"
                : "GitHub Actions (build artifacts only)";
    }

    private static string DescribeVersionRule(VersionStrategy strategy)
    {
        return strategy switch
        {
            VersionStrategy.Manual => "manual",
            VersionStrategy.GitTag => "from git tag",
            VersionStrategy.Calendar => "calendar UTC",
            VersionStrategy.RunNumber => "from GitHub run number",
            VersionStrategy.Custom => "custom expression",
            _ => string.Empty
        };
    }
}
