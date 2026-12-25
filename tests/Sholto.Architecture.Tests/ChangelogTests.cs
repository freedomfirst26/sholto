using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>CHANGELOG.md keeps the shape the release needs: release.yml finds a version's notes by its heading, and
/// everything under Unreleased is published as written.</summary>
public sealed partial class ChangelogTests
{
    private readonly string[] _headings = ["New", "Improved", "Fixed", "Housekeeping"];
    private readonly SourceFiles _sources = new();

    [GeneratedRegex(@"^v(?<version>\d+\.\d+\.\d+)(?: — \d{4}-\d{2}-\d{2})?$")]
    private static partial Regex Release();

    [Fact]
    public void The_changelog_has_the_shape_a_release_needs()
    {
        var problems = Problems(File.ReadAllText(Path.Combine(_sources.RepoRoot(), "CHANGELOG.md")));

        Assert.True(problems.Count == 0, "CHANGELOG.md:\n  " + string.Join("\n  ", problems));
    }

    [Theory]
    [InlineData("## Unreleased\n### New\n- **A.** Press `SHIFT` in `~/.config/sholto/settings.json`.\n## v1.10.0 — 2026-01-02\n## v1.9.0\n", null)]
    [InlineData("## v1.0.0\n", "the first section must be \"## Unreleased\"")]
    [InlineData("## Unreleased\n### Added\n- x\n", "\"### Added\"")]
    [InlineData("## Unreleased\n### Fixed\n- x\n### Fixed\n- y\n", "twice")]
    [InlineData("## Unreleased\n### Fixed\n- `DeckSession` no longer drops frames.\n", "DeckSession")]
    [InlineData("## Unreleased\n## 1.2.0\n", "\"## 1.2.0\"")]
    [InlineData("## Unreleased\n## v1.9.0\n## v1.10.0\n", "newest first")]
    public void A_planted_mistake_is_found(string text, string? expected)
    {
        var problems = string.Join("\n", Problems(text));

        if (expected is null) Assert.Equal("", problems);
        else Assert.Contains(expected, problems);
    }

    private List<string> Problems(string text)
    {
        var problems = new List<string>();
        var sections = Regex.Split(text, "^## ", RegexOptions.Multiline).Skip(1).ToList();
        if (sections.Count == 0 || Title(sections[0]) != "Unreleased") return ["the first section must be \"## Unreleased\"; add it back, empty if there is nothing in it."];

        var unreleased = Regex.Matches(sections[0], @"^### (.*)$", RegexOptions.Multiline).Select(match => match.Groups[1].Value.Trim()).ToList();
        problems.AddRange(unreleased.Except(_headings).Select(heading => $"\"### {heading}\" under Unreleased is not one of {string.Join(", ", _headings)}."));
        problems.AddRange(unreleased.GroupBy(heading => heading).Where(group => group.Count() > 1).Select(group => $"\"### {group.Key}\" is there twice under Unreleased; merge the two."));
        problems.AddRange(new MarkdownText(sections[0]).NamedCode().Select(code => $"{code.Name} is a name from the code. Release notes are for DJs: say what changed at the decks."));

        var versions = new List<Version>();
        foreach (var title in sections.Skip(1).Select(Title))
        {
            if (Release().Match(title) is { Success: true } release) versions.Add(Version.Parse(release.Groups["version"].Value));
            else problems.Add($"\"## {title}\" must read \"## vX.Y.Z — YYYY-MM-DD\", or release.yml will not find the notes.");
        }
        if (!versions.SequenceEqual(versions.Distinct().OrderDescending())) problems.Add("the versions must be newest first, each once.");
        return problems;
    }

    private string Title(string section) => section.Split('\n')[0].Trim();
}
