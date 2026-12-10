using System.Text;

namespace BetterLyrics.Plugins.Generator.Core.Generation;

internal static class TemplateStore
{
    private const string ResourcePrefix = "BetterLyrics.Plugins.Generator.Core.Templates.";

    public static string Load(string name)
    {
        var assembly = typeof(TemplateStore).Assembly;
        var resourceName = ResourcePrefix + name;
        using var stream = assembly.GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException($"Embedded template '{name}' was not found.");

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }
}
