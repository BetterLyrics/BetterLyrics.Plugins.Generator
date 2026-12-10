using BetterLyrics.Sdk.Abstractions.Plugins;
using BetterLyrics.Sdk.Interfaces.Plugins;
using BetterLyrics.Sdk.Models.Lyrics;

namespace {{Namespace}};

public sealed class Plugin : PluginBase<Config>, ILyricsSource
{
    public override string Title { get; set; } = {{TitleLiteral}};

    public async Task<LyricsSearchResult> GetLyricsAsync(string title, string artist, string album,
        double duration, CancellationToken token)
    {
        // TODO: query your service and put LRC, ESLRC or TTML text into Raw.
        // Return an empty Raw value when there is no match.
        await Task.Yield();

        return new LyricsSearchResult(null, null, null, null, null);
    }
}
