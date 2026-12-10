using BetterLyrics.Plugins.Generator.Core.Models;

namespace BetterLyrics.Plugins.Generator.Core.Catalog;

public static class CapabilityCatalog
{
    public static IReadOnlyList<CapabilityInfo> All { get; } =
    [
        new()
        {
            Capability = PluginCapability.LyricsSource,
            FolderName = "Source",
            CliName = "source",
            DisplayName = "Lyrics source",
            InterfaceName = "ILyricsSource",
            Summary = "Search providers that return LRC, ESLRC or TTML.",
            DefaultName = "MyLyricsSource",
            DefaultDescription = "Searches lyrics from my service.",
            SampleSetting = "api"
        },
        new()
        {
            Capability = PluginCapability.Translator,
            FolderName = "Translation",
            CliName = "translation",
            DisplayName = "Translator",
            InterfaceName = "ILyricsTranslator",
            Summary = "Machine translation of lyric lines.",
            DefaultName = "MyTranslator",
            DefaultDescription = "Translates lyrics with my service.",
            SampleSetting = "api"
        },
        new()
        {
            Capability = PluginCapability.Transliterator,
            FolderName = "Transliteration",
            CliName = "transliteration",
            DisplayName = "Transliterator",
            InterfaceName = "ILyricsTransliterator",
            Summary = "Converts text to another writing system, e.g. romaji.",
            DefaultName = "MyTransliterator",
            DefaultDescription = "Transliterates lyrics with my rules.",
            SampleSetting = "switch"
        },
        new()
        {
            Capability = PluginCapability.PostProcessor,
            FolderName = "PostProcessor",
            CliName = "postprocessor",
            DisplayName = "Post-processor",
            InterfaceName = "ILyricsPostProcessor",
            Summary = "Rewrites the final lyric lines after all built-in processing.",
            DefaultName = "MyPostProcessor",
            DefaultDescription = "Post-processes final lyric lines.",
            SampleSetting = "switch"
        },
        new()
        {
            Capability = PluginCapability.AiService,
            FolderName = "AI",
            CliName = "ai",
            DisplayName = "AI service",
            InterfaceName = "IAIService",
            Summary = "Shared AI model that other plugins can use.",
            DefaultName = "MyAiService",
            DefaultDescription = "Provides a local AI model to other plugins.",
            SampleSetting = "api"
        }
    ];

    public static CapabilityInfo Get(PluginCapability capability)
    {
        return All.First(info => info.Capability == capability);
    }

    public static CapabilityInfo? FindByCliName(string value)
    {
        var normalized = value.Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .ToLowerInvariant();

        return normalized switch
        {
            "source" or "lyricssource" => Get(PluginCapability.LyricsSource),
            "translation" or "translator" => Get(PluginCapability.Translator),
            "transliteration" or "transliterator" => Get(PluginCapability.Transliterator),
            "postprocessor" => Get(PluginCapability.PostProcessor),
            "ai" or "aiservice" => Get(PluginCapability.AiService),
            _ => null
        };
    }
}
