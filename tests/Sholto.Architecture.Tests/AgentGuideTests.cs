using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>CLAUDE.md is read in full by every agent in every session, so it stays short, and what may never be cut from it is
/// listed here.</summary>
public sealed class AgentGuideTests
{
    // About 2,000 tokens. It was 7,900 before the rules became checks.
    private const int MostCharacters = 8000;

    // The rules a check cannot fully hold and that must not be broken once. Reword one here and there together.
    private readonly string[] _mustSay =
    [
        "Never write a personal name",
        "Never push to `main`, merge into `main` or tag a final release",
        "is a PR that the maintainer approves and merges",
        "Never kill a process you did not start",
        "Never add a Claude co-author trailer",
        "Never use the real music library or real file paths",
        "Never delete `develop`",
        "Never commit to a branch after its PR has merged",
        "works on real hardware are the maintainer's too",
    ];

    private readonly SourceFiles _sources = new();

    [Fact]
    public void The_text_every_session_loads_stays_short()
    {
        var root = _sources.RepoRoot();
        // Both are loaded on their own; .claude/CLAUDE.md is where some tools add a section.
        var loaded = new[] { Path.Combine(root, "CLAUDE.md"), Path.Combine(root, ".claude", "CLAUDE.md") }.Where(File.Exists);
        var length = loaded.Sum(path => File.ReadAllText(path).Length);

        Assert.True(length <= MostCharacters,
            $"CLAUDE.md (with .claude/CLAUDE.md) is {length} characters; at most {MostCharacters} are loaded into every session.\n"
            + "Fix: turn a rule into a check in this project (its failure message can say the rest), or move the text to the page in docs/ where someone "
            + "needs it, with a line in the table \"Read when you need it\".");
    }

    [Fact]
    public void The_rules_that_may_not_be_broken_once_are_in_it()
    {
        // A line break in the middle of a sentence is not a change.
        var guide = Regex.Replace(File.ReadAllText(Path.Combine(_sources.RepoRoot(), "CLAUDE.md")), @"\s+", " ");

        var missing = _mustSay.Where(rule => !guide.Contains(rule, StringComparison.Ordinal)).ToList();

        Assert.True(missing.Count == 0,
            "CLAUDE.md no longer says these. They protect the maintainer's name, machine and releases, and stay as text even where a check exists. Put them back:\n  "
            + string.Join("\n  ", missing));
    }
}
