using BetterLyrics.Sdk.Abstractions.Plugins;
using BetterLyrics.Sdk.Interfaces.Plugins;
using NLanguageTag;

namespace {{Namespace}};

public sealed class Plugin : PluginBase<Config>, ILyricsTranslator
{
    public override string Title { get; set; } = {{TitleLiteral}};

    public async Task<string?> GetTranslationAsync(string text, LanguageTag? targetLangTag,
        CancellationToken token)
    {
        // TODO: translate text. Return null or an empty string to let the next translator run.
        await Task.Yield();

        return null;
    }
}
