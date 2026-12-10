using System.Text;
using BetterLyrics.Plugins.Generator.Core.Generation;
using BetterLyrics.Plugins.Generator.Core.Validation;
using Spectre.Console;

namespace BetterLyrics.Plugins.Generator;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
        }
        catch
        {
            // Redirected consoles can reject the encoding change.
        }

        try
        {
            return Run(args);
        }
        catch (InputValidationException ex)
        {
            ConsoleRenderer.PrintValidationErrors(ex.Errors);
            return 1;
        }
        catch (ArgumentException ex)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(ex.Message)}[/]");
            AnsiConsole.MarkupLine("[grey]Run blp-new --help for usage.[/]");
            return 1;
        }
        catch (OperationCanceledException)
        {
            AnsiConsole.MarkupLine("[yellow]Cancelled.[/]");
            return 130;
        }
        catch (InvalidOperationException ex) when (
            Console.IsInputRedirected &&
            ex.Message.Contains("non-interactive", StringComparison.OrdinalIgnoreCase))
        {
            AnsiConsole.MarkupLine(
                "[yellow]Interactive prompts need a terminal.[/] Run blp-new in PowerShell or Windows Terminal, " +
                "or pass --yes together with the options you need.");
            return 1;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine("[red]Unexpected error:[/]");
            AnsiConsole.WriteException(ex);
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        var arguments = CliArguments.Parse(args);
        if (arguments.Help)
        {
            PrintHelp();
            return 0;
        }

        if (arguments.ShowVersion)
        {
            AnsiConsole.WriteLine(typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.0.0");
            return 0;
        }

        var options = new ConsoleWizard(arguments).Collect();
        var generator = new PluginGenerator();
        var result = generator.Generate(options);

        if (!arguments.Yes && !ConsoleRenderer.ConfirmPlan(options, result))
        {
            AnsiConsole.MarkupLine("[yellow]Cancelled; no files were written.[/]");
            return 1;
        }

        AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .Start("Writing files...", _ => PluginGenerator.Write(result));

        if (ProjectLauncher.TrySeedHostManifest(result.RootPath))
        {
            AnsiConsole.MarkupLine(
                "[grey]Copied the BetterLyrics host manifest from the sibling checkout.[/]");
        }

        string? gitWarning = null;
        if (options.InitializeGit)
        {
            try
            {
                ProjectLauncher.InitializeRepository(result.RootPath, options.RepositoryUrl);
            }
            catch (Exception ex)
            {
                gitWarning = ex.Message;
            }
        }

        ConsoleRenderer.ShowSuccess(options, result, gitWarning);

        if (options.OpenInVisualStudio)
        {
            try
            {
                var visualStudio = ProjectLauncher.FindVisualStudio();
                if (visualStudio == null)
                {
                    AnsiConsole.MarkupLine("[yellow]Visual Studio was not found; open the solution manually.[/]");
                }
                else
                {
                    var solution = Path.Combine(result.RootPath, $"{result.PluginId}.slnx");
                    ProjectLauncher.OpenSolution(visualStudio, solution);
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine(
                    $"[yellow]Could not open Visual Studio: {Markup.Escape(ex.Message)}[/]");
            }
        }

        return 0;
    }

    private static void PrintHelp()
    {
        AnsiConsole.WriteLine("""
            BetterLyrics plugin generator

            Usage:
              blp-new [options]

            With no options the wizard asks for every value. Pass options to skip prompts;
            add --yes to accept defaults and generate without confirmation.

            Options:
              --capability <source|translation|transliteration|postprocessor|ai>
              --name <PascalCase>            Last segment of the plugin id
              --title <text>                 Title shown in the plugin list
              --author <text>
              --description <text>
              --repo <url>                   GitHub repository, e.g. https://github.com/owner/repo
              --pipeline <github|local>      GitHub Actions workflow or local build only
              --release / --no-release       Create GitHub releases from CI
              --version-strategy <manual|tag|calendar|run|custom>
              --base-version <x.y.z>         Initial or fallback version (default 1.0.0)
              --custom-version <expression>  Tokens: {tag}, {run_number}, {short_sha},
                                             {base}, {date:yyyy.MM.dd}
              --output <folder>              Must be new or empty (default: ./<plugin id>)
              --sample / --no-sample         Include a sample setting in Config.cs
              --git / --no-git               Initialize a git repository on main
              --open / --no-open             Open the solution in Visual Studio
              --yes                          Accept defaults and skip the confirmation
              --version                      Print the tool version
              --help

            Examples:
              blp-new
              blp-new --capability source --name MySource --pipeline github ^
                      --version-strategy run --output C:\Plugins\MySource --yes
            """);
    }
}
