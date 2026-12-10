namespace BetterLyrics.Plugins.Generator.Core.Models;

public sealed class GeneratedFile
{
    public required string RelativePath { get; init; }

    public required string Content { get; init; }
}

public sealed class GenerationResult
{
    public required string RootPath { get; init; }

    public required string PluginId { get; init; }

    public required string ProjectPath { get; init; }

    public required IReadOnlyList<GeneratedFile> Files { get; init; }
}
