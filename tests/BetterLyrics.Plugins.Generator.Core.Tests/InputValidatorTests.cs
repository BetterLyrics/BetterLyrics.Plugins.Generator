using BetterLyrics.Plugins.Generator.Core.Validation;

namespace BetterLyrics.Plugins.Generator.Core.Tests;

public sealed class InputValidatorTests
{
    [Theory]
    [InlineData("MySource", true)]
    [InlineData("A1B2", true)]
    [InlineData("", false)]
    [InlineData("my source", false)]
    [InlineData("My.Source", false)]
    [InlineData("1Source", false)]
    [InlineData("class", false)]
    public void ValidateName_EnforcesPascalCase(string name, bool valid)
    {
        Assert.Equal(valid, InputValidator.ValidateName(name) == null);
    }

    [Theory]
    [InlineData("https://github.com/owner/repo", "https://github.com/owner/repo")]
    [InlineData("https://github.com/owner/repo.git", "https://github.com/owner/repo")]
    [InlineData("http://www.github.com/owner/repo/", "https://github.com/owner/repo")]
    [InlineData("github.com/owner/repo", "https://github.com/owner/repo")]
    [InlineData("https://gitlab.com/owner/repo", null)]
    [InlineData("owner/repo", null)]
    public void NormalizeRepositoryUrl_AcceptsGitHubReferences(string input, string? expected)
    {
        Assert.Equal(expected, InputValidator.NormalizeRepositoryUrl(input));
    }

    [Theory]
    [InlineData("1.0.0", true)]
    [InlineData("1.2.3.4", true)]
    [InlineData("2026.12.10", true)]
    [InlineData("1.0.0-beta.1", true)]
    [InlineData("1.0", true)]
    [InlineData("v1.0.0", false)]
    [InlineData("", false)]
    public void ValidateBaseVersion_RequiresVersionShape(string version, bool valid)
    {
        Assert.Equal(valid, InputValidator.ValidateBaseVersion(version) == null);
    }
}
