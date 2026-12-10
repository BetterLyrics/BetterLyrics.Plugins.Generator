using BetterLyrics.Sdk.Abstractions.Plugins;
using BetterLyrics.Sdk.Interfaces.Plugins;
using NLanguageTag;

namespace {{Namespace}};

public sealed class Plugin : PluginBase<Config>, ILyricsTransliterator
{
    public override string Title { get; set; } = {{TitleLiteral}};

    public async Task<string?> GetTransliterationAsync(string text, LanguageTag? targetLangTag,
        CancellationToken token)
    {
        // TODO: transliterate text. Return null or an empty string to keep the original.
        await Task.Yield();

        return null;
    }
}
