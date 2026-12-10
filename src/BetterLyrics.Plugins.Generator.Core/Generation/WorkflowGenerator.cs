using System.Text;
using BetterLyrics.Plugins.Generator.Core.Models;

namespace BetterLyrics.Plugins.Generator.Core.Generation;

internal static class WorkflowGenerator
{
    public static string Generate(PluginOptions options, string pluginId)
    {
        var triggers = new StringBuilder();
        if (options.VersionStrategy == VersionStrategy.GitTag)
        {
            triggers.AppendLine("  push:");
            triggers.AppendLine("    tags:");
            triggers.AppendLine("      - 'v*'");
        }
        else
        {
            triggers.AppendLine("  push:");
            triggers.AppendLine("    branches:");
            triggers.AppendLine("      - main");
        }

        triggers.Append("  workflow_dispatch:");

        var releaseInput = string.Empty;
        var permissions = string.Empty;
        var releaseStep = string.Empty;

        if (options.CreateRelease)
        {
            releaseInput =
                """
                    inputs:
                      release:
                        description: Create a GitHub release from this build
                        type: boolean
                        default: false
                """;

            permissions = "\npermissions:\n  contents: write\n\n";

            releaseStep =
                """

                      - name: Publish GitHub release
                        if: github.ref_type == 'tag' || (github.event_name == 'workflow_dispatch' && inputs.release)
                        uses: softprops/action-gh-release@v2
                        with:
                          tag_name: ${{ github.ref_type == 'tag' && github.ref_name || format('v{0}', steps.version.outputs.version) }}
                          name: v${{ steps.version.outputs.version }}
                          generate_release_notes: true
                          files: __PLUGIN_ID__/Dist/*.blp
                """.Replace("__PLUGIN_ID__", pluginId, StringComparison.Ordinal);
        }

        var tokens = new Dictionary<string, string>
        {
            ["Triggers"] = triggers.ToString(),
            ["ReleaseInput"] = releaseInput,
            ["Permissions"] = permissions,
            ["ReleaseStep"] = releaseStep,
            ["PluginId"] = pluginId
        };

        var workflow = TokenRenderer.Render(TemplateStore.Load("workflow.yml.tpl"), tokens);
        return workflow.TrimEnd() + "\n";
    }
}
