using BetterLyrics.Sdk.Abstractions.Plugins;
using BetterLyrics.Sdk.Interfaces.Plugins;

namespace {{Namespace}};

public sealed class Plugin : PluginBase<Config>, IAIService
{
    public override string Title { get; set; } = {{TitleLiteral}};

    public async Task<string> ChatAsync(string systemPrompt, string userPrompt)
    {
        // TODO: call your local model and return the generated text.
        await Task.Yield();

        return string.Empty;
    }
}
