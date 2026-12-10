namespace BetterLyrics.Plugins.Generator;

public sealed class CliArguments
{
    public string? Capability { get; private set; }
    public string? Name { get; private set; }
    public string? Title { get; private set; }
    public string? Author { get; private set; }
    public string? Description { get; private set; }
    public string? RepositoryUrl { get; private set; }
    public string? Pipeline { get; private set; }
    public string? VersionStrategy { get; private set; }
    public string? BaseVersion { get; private set; }
    public string? CustomVersion { get; private set; }
    public string? Output { get; private set; }
    public bool? CreateRelease { get; private set; }
    public bool? InitializeGit { get; private set; }
    public bool? IncludeSample { get; private set; }
    public bool? OpenInVisualStudio { get; private set; }
    public bool Yes { get; private set; }
    public bool Help { get; private set; }
    public bool ShowVersion { get; private set; }

    public static CliArguments Parse(string[] args)
    {
        var result = new CliArguments();

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal) && arg != "-h")
                throw new ArgumentException($"Unexpected argument '{arg}'. Run blp-new --help for usage.");

            var equals = arg.IndexOf('=');
            var key = equals >= 0 ? arg[..equals] : arg;
            string? inlineValue = equals >= 0 ? arg[(equals + 1)..] : null;

            string TakeValue()
            {
                if (inlineValue != null) return inlineValue;
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException($"Option '{key}' needs a value.");
                return args[++i];
            }

            switch (key)
            {
                case "--help":
                case "-h":
                    result.Help = true;
                    break;
                case "--version":
                    result.ShowVersion = true;
                    break;
                case "--capability": result.Capability = TakeValue(); break;
                case "--name": result.Name = TakeValue(); break;
                case "--title": result.Title = TakeValue(); break;
                case "--author": result.Author = TakeValue(); break;
                case "--description": result.Description = TakeValue(); break;
                case "--repo": result.RepositoryUrl = TakeValue(); break;
                case "--pipeline": result.Pipeline = TakeValue(); break;
                case "--version-strategy": result.VersionStrategy = TakeValue(); break;
                case "--base-version": result.BaseVersion = TakeValue(); break;
                case "--custom-version": result.CustomVersion = TakeValue(); break;
                case "--output": result.Output = TakeValue(); break;
                case "--release": result.CreateRelease = true; break;
                case "--no-release": result.CreateRelease = false; break;
                case "--git": result.InitializeGit = true; break;
                case "--no-git": result.InitializeGit = false; break;
                case "--sample": result.IncludeSample = true; break;
                case "--no-sample": result.IncludeSample = false; break;
                case "--open": result.OpenInVisualStudio = true; break;
                case "--no-open": result.OpenInVisualStudio = false; break;
                case "--yes": result.Yes = true; break;
                default:
                    throw new ArgumentException($"Unknown option '{key}'. Run blp-new --help for usage.");
            }
        }

        return result;
    }
}
