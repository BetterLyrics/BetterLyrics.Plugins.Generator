using BetterLyrics.Plugins.Generator.Core.Models;
using BetterLyrics.Plugins.Generator.Core.Versioning;

namespace BetterLyrics.Plugins.Generator.Core.Tests;

public sealed class VersionRuleTests
{
    private static readonly DateTime Date = new(2026, 12, 10, 8, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Preview_Manual_UsesBaseVersion()
    {
        var rule = new VersionRule(VersionStrategy.Manual, "2.1.0", string.Empty);
        Assert.Equal("2.1.0", rule.Preview(Date));
    }

    [Fact]
    public void Preview_GitTag_StripsTagPrefix()
    {
        var rule = new VersionRule(VersionStrategy.GitTag, "1.0.0", string.Empty);
        Assert.Equal("1.5.0", rule.Preview(Date, refName: "v1.5.0"));
    }

    [Fact]
    public void Preview_Calendar_UsesUtcDate()
    {
        var rule = new VersionRule(VersionStrategy.Calendar, "1.0.0", string.Empty);
        Assert.Equal("2026.12.10", rule.Preview(Date));
    }

    [Fact]
    public void Preview_RunNumber_UsesRun()
    {
        var rule = new VersionRule(VersionStrategy.RunNumber, "1.0.0", string.Empty);
        Assert.Equal("1.0.42", rule.Preview(Date, runNumber: 42));
    }

    [Theory]
    [InlineData("1.0.{run_number}", "1.0.42")]
    [InlineData("1.0.{base}", "1.0.1.0.0")]
    [InlineData("{date:yyyyMMdd}.{short_sha}", "20261210.abc1234")]
    [InlineData("1.0.{tag}", "1.0.1.2.3")]
    public void Preview_Custom_ExpandsTokens(string expression, string expected)
    {
        var rule = new VersionRule(VersionStrategy.Custom, "1.0.0", expression);
        Assert.Equal(expected, rule.Preview(Date, 42, "v1.2.3", "tag", "abc1234"));
    }

    [Theory]
    [InlineData("1.0.{run_number}")]
    [InlineData("{date:yyyy.MM.dd}-{short_sha}")]
    [InlineData("2.0.0")]
    public void ValidateCustomExpression_AcceptsSafeExpressions(string expression)
    {
        Assert.Empty(VersionRule.ValidateCustomExpression(expression, "1.0.0"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.0.{unknown}")]
    [InlineData("1.0.{run_number")]
    [InlineData("1.0.$(whoami)")]
    [InlineData("1.0.\"; Remove-Item C:\\")]
    [InlineData("1.0.{date:yyyy'MM}")]
    public void ValidateCustomExpression_RejectsUnsafeExpressions(string expression)
    {
        Assert.NotEmpty(VersionRule.ValidateCustomExpression(expression, "1.0.0"));
    }

    [Fact]
    public void BuildPowerShellBlock_ForCustom_UsesScriptVariables()
    {
        var rule = new VersionRule(VersionStrategy.Custom, "1.0.0", "1.0.{run_number}.{date:yyyyMMdd}");
        var block = rule.BuildPowerShellBlock();

        Assert.Contains("$RunNumber", block);
        Assert.Contains("(Get-Date)", block);
        Assert.DoesNotContain("$(whoami)", block);
    }

    [Fact]
    public void GeneratedVersionScript_DefaultLocalRun_FallsBackToBase()
    {
        var options = TestOptions.Create();
        options.VersionStrategy = VersionStrategy.RunNumber;
        var result = new Generation.PluginGenerator().Generate(options);

        var script = result.Files.Single(file => file.RelativePath == "eng/version.ps1").Content;
        Assert.Contains("$BaseVersion = '1.0.0'", script);
        Assert.Contains("$version = '1.0.' + $RunNumber", script);
        Assert.Contains("^\\d+(\\.\\d+){1,3}", script);
    }

    [Fact]
    public void GeneratedVersionScript_ForCustomRunNumber_FallsBackLocally()
    {
        var options = TestOptions.Create();
        options.VersionStrategy = VersionStrategy.Custom;
        options.CustomVersionExpression = "1.0.{run_number}";
        var result = new Generation.PluginGenerator().Generate(options);

        var script = result.Files.Single(file => file.RelativePath == "eng/version.ps1").Content;
        Assert.Contains("IsNullOrWhiteSpace($RunNumber)", script);
        Assert.Contains("$version = $BaseVersion", script);
        Assert.Contains("$version = \"1.0.$RunNumber\"", script);
    }

    [Fact]
    public void GeneratedVersionScript_ForGitTag_UsesTag()
    {
        var options = TestOptions.Create();
        options.VersionStrategy = VersionStrategy.GitTag;
        var result = new Generation.PluginGenerator().Generate(options);

        var script = result.Files.Single(file => file.RelativePath == "eng/version.ps1").Content;
        Assert.Contains("$RefType -eq 'tag'", script);
        Assert.Contains("$version = $tagValue", script);
    }
}
