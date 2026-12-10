namespace BetterLyrics.Plugins.Generator.Core.Models;

public sealed class CapabilityInfo
{
    public required PluginCapability Capability { get; init; }

    /// <summary>Folder segment used in the plugin id, e.g. <c>Source</c>.</summary>
    public required string FolderName { get; init; }

    /// <summary>Stable identifier used on the command line, e.g. <c>source</c>.</summary>
    public required string CliName { get; init; }

    public required string DisplayName { get; init; }

    public required string InterfaceName { get; init; }

    public required string Summary { get; init; }

    public required string DefaultName { get; init; }

    public required string DefaultDescription { get; init; }

    /// <summary>Which sample setting is generated: <c>api</c>, <c>switch</c> or <c>none</c>.</summary>
    public required string SampleSetting { get; init; }
}
