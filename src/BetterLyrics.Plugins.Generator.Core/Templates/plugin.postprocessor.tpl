using BetterLyrics.Sdk.Abstractions.Plugins;
using BetterLyrics.Sdk.Interfaces.Plugins;
using BetterLyrics.Sdk.Models.Lyrics;

namespace {{Namespace}};

public sealed class Plugin : PluginBase<Config>, ILyricsPostProcessor
{
    public override string Title { get; set; } = {{TitleLiteral}};

    public async Task<LyricsPostProcessResult?> PostProcessAsync(LyricsPostProcessRequest request,
        CancellationToken token)
    {
        // TODO: rewrite request.Lines and return new LyricsPostProcessResult { Lines = ... }.
        // Post-processors run on every lyric parse, so keep the work local and fast.
        await Task.Yield();

        return LyricsPostProcessResult.Unchanged;
    }
}
