using System.Diagnostics;
using System.Text.RegularExpressions;

namespace BetterLyrics.Plugins.Generator;

internal static partial class ProjectLauncher
{
    [GeneratedRegex(@"github\.com[:/](?<owner>[A-Za-z0-9_.-]+)/(?<repo>[A-Za-z0-9_.-]+?)(\.git)?/?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex GitHubRemotePattern();

    public static bool IsGitAvailable()
    {
        var (exitCode, _, _) = RunProcess("git", "--version");
        return exitCode == 0;
    }

    public static string? GetGlobalUserName()
    {
        var (exitCode, output, _) = RunProcess("git", "config --global user.name");
        return exitCode == 0 && !string.IsNullOrWhiteSpace(output) ? output.Trim() : null;
    }

    public static string? DetectGitHubRepository(string directory)
    {
        var (exitCode, output, _) = RunProcess("git", "config --get remote.origin.url", directory);
        if (exitCode != 0 || string.IsNullOrWhiteSpace(output)) return null;

        var match = GitHubRemotePattern().Match(output.Trim());
        if (!match.Success) return null;

        return $"https://github.com/{match.Groups["owner"].Value}/{match.Groups["repo"].Value}";
    }

    public static string? FindVisualStudio()
    {
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var vswhere = Path.Combine(programFilesX86, "Microsoft Visual Studio", "Installer", "vswhere.exe");
        if (!File.Exists(vswhere)) return null;

        var (exitCode, output, _) = RunProcess(vswhere, "-latest -prerelease -property productPath");
        var path = output.Trim();
        return exitCode == 0 && File.Exists(path) ? path : null;
    }

    /// <summary>
    /// Copies BetterLyrics.WinUI3.deps.json from a sibling BetterLyrics checkout into .host so the first
    /// build in Visual Studio works without running eng/get-host.ps1 first.
    /// </summary>
    public static bool TrySeedHostManifest(string rootPath)
    {
        var parent = Path.GetDirectoryName(rootPath);
        if (string.IsNullOrEmpty(parent)) return false;

        var hostRoot = Path.Combine(parent, "BetterLyrics");
        if (!Directory.Exists(hostRoot)) return false;

        var manifest = FindHostManifest(hostRoot);
        if (manifest == null) return false;

        var targetDirectory = Path.Combine(rootPath, ".host");
        Directory.CreateDirectory(targetDirectory);
        File.Copy(manifest, Path.Combine(targetDirectory, "BetterLyrics.WinUI3.deps.json"), overwrite: true);
        return true;
    }

    private static string? FindHostManifest(string hostRoot)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "BetterLyrics.WinUI3.deps.json",
            "BetterLyrics.deps.json"
        };

        try
        {
            return Directory.EnumerateFiles(hostRoot, "*.deps.json", SearchOption.AllDirectories)
                .Where(path => names.Contains(Path.GetFileName(path)))
                .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
                    StringComparison.OrdinalIgnoreCase))
                .Select(path => new FileInfo(path))
                .OrderByDescending(info => info.LastWriteTimeUtc)
                .Select(info => info.FullName)
                .FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void InitializeRepository(string rootPath, string repositoryUrl)
    {
        var (exitCode, _, error) = RunProcess("git", "init -b main", rootPath);
        if (exitCode != 0)
            throw new InvalidOperationException($"git init failed: {error.Trim()}");

        if (string.IsNullOrWhiteSpace(repositoryUrl)) return;

        var (remoteExitCode, _, remoteError) = RunProcess("git", $"remote add origin \"{repositoryUrl}\"", rootPath);
        if (remoteExitCode != 0)
            throw new InvalidOperationException($"git remote add failed: {remoteError.Trim()}");
    }

    public static void OpenSolution(string visualStudioPath, string solutionPath)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = visualStudioPath,
            Arguments = $"\"{solutionPath}\"",
            UseShellExecute = true
        });
    }

    public static (int ExitCode, string Output, string Error) RunProcess(string fileName, string arguments,
        string? workingDirectory = null)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            WorkingDirectory = workingDirectory ?? Environment.CurrentDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException($"Could not start '{fileName}'.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output, error);
    }
}
