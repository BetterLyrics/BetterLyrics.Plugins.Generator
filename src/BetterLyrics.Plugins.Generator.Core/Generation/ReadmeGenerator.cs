using System.Text;
using BetterLyrics.Plugins.Generator.Core.Models;

namespace BetterLyrics.Plugins.Generator.Core.Generation;

internal static class ReadmeGenerator
{
    public static string Generate(PluginOptions options, CapabilityInfo capability, string pluginId)
    {
        var githubSection = BuildGitHubSection(options);
        var versionSection = BuildVersionSection(options, pluginId);

        var tokens = new Dictionary<string, string>
        {
            ["PluginId"] = pluginId,
            ["Description"] = TextEscaping.SingleLine(options.Description),
            ["CapabilityDisplay"] = capability.DisplayName,
            ["InterfaceName"] = capability.InterfaceName,
            ["GitHubSection"] = githubSection,
            ["VersionSection"] = versionSection
        };

        return TokenRenderer.Render(TemplateStore.Load("README.md.tpl"), tokens);
    }

    private static string BuildGitHubSection(PluginOptions options)
    {
        if (options.Pipeline == BuildPipeline.Local)
        {
            return """
                This repository was generated without a GitHub Actions workflow. Build locally with
                `eng\build.cmd`, or add a workflow later.
                """;
        }

        var builder = new StringBuilder();
        builder.AppendLine("The generated workflow in `.github/workflows/build.yml` runs on every push to `main` and on manual dispatch.");
        builder.AppendLine("It resolves the version with `eng\\version.ps1`, builds the plugin, uploads the `.blp` as a build artifact");

        if (!options.CreateRelease)
        {
            builder.AppendLine("and stops there. Add `softprops/action-gh-release` to the workflow when you are ready to publish releases.");
            return builder.ToString().TrimEnd();
        }

        builder.AppendLine("and publishes a GitHub release when the run is triggered by a tag or by a manual dispatch with **Create a GitHub release** checked.");
        builder.AppendLine();

        if (options.VersionStrategy == VersionStrategy.GitTag)
        {
            builder.AppendLine("Publish a release by pushing a tag:");
            builder.AppendLine();
            builder.AppendLine("```shell");
            builder.AppendLine("git tag v1.2.3");
            builder.AppendLine("git push origin v1.2.3");
            builder.AppendLine("```");
        }
        else
        {
            builder.AppendLine("Run the workflow manually from the Actions tab and check **Create a GitHub release**.");
        }

        return builder.ToString().TrimEnd();
    }

    private static string BuildVersionSection(PluginOptions options, string pluginId)
    {
        return options.VersionStrategy switch
        {
            VersionStrategy.Manual =>
                $"The version comes from `<Version>` in `{pluginId}\\{pluginId}.csproj`. Bump it before a release.",
            VersionStrategy.GitTag =>
                "Push a tag such as `v1.2.3`; the tag without the `v` becomes the plugin version. Local builds use the latest reachable tag and fall back to the project version.",
            VersionStrategy.Calendar =>
                "Every build uses the current UTC date as the version, for example `2026.12.10`. Several builds on the same day share one version.",
            VersionStrategy.RunNumber =>
                "GitHub Actions uses `1.0.<GITHUB_RUN_NUMBER>`, so every run gets a unique version. Local builds fall back to the project version.",
            VersionStrategy.Custom =>
                $"The version follows `{options.CustomVersionExpression}`. Available tokens: `{{tag}}`, `{{run_number}}`, `{{short_sha}}`, `{{base}}` and `{{date:yyyy.MM.dd}}`.",
            _ => string.Empty
        };
    }
}
