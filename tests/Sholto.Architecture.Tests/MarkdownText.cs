using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>What a Markdown file points at: its links, the anchors it offers, and the repository paths and code names it
/// mentions in backticks.</summary>
public sealed partial class MarkdownText
{
    private readonly List<(int Line, string Text)> _prose = [];
    private readonly List<(int Line, string Text)> _fenced = [];

    public MarkdownText(string text)
    {
        var fenced = false;
        var number = 0;
        foreach (var line in text.Split('\n'))
        {
            number++;
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal)) fenced = !fenced;
            else (fenced ? _fenced : _prose).Add((number, line));
        }
    }

    [GeneratedRegex(@"\]\((?<to>[^)\s]+)(?:\s+""[^""]*"")?\)|(?:href|src|srcset)=""(?<to>[^""]+)""")]
    private static partial Regex Link();

    [GeneratedRegex(@"^#{1,6}\s+(?<title>.*?)\s*$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"(?:id|name)=""(?<id>[^""]+)""")]
    private static partial Regex HtmlId();

    [GeneratedRegex(@"`(?<code>[^`]+)`")]
    private static partial Regex Code();

    [GeneratedRegex(@"^(?:src|tests|tools|docs|site|pictures|\.github|\.claude)/[\w./-]*(?::\d+(?:-\d+)?)?$")]
    private static partial Regex RepositoryPath();

    [GeneratedRegex(@"(?<![\w/.-])(?:src|tests|tools|docs|site)/[\w./-]+")]
    private static partial Regex PathInCommand();

    // Two capitals or more ("DeckSession", "SholtoOptions.Create"), so plain words and shell commands are left alone.
    [GeneratedRegex(@"^[A-Z][a-z0-9]+(?:[A-Z][A-Za-z0-9]*)+(?:\.[A-Z]\w+)*$")]
    private static partial Regex CodeName();

    /// <summary>Every link that is not to another site.</summary>
    public IEnumerable<(int Line, string To)> LocalLinks() =>
        _prose.SelectMany(line => Link().Matches(line.Text).Select(match => (line.Line, match.Groups["to"].Value)))
            .Where(link => !Regex.IsMatch(link.Value, "^(?:https?:|mailto:)"));

    /// <summary>The names a link may put after "#": GitHub's version of each heading, and HTML ids.</summary>
    public IReadOnlySet<string> Anchors()
    {
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (_, text) in _prose)
        {
            if (Heading().Match(text) is { Success: true } heading)
            {
                var slug = Slug(heading.Groups["title"].Value);
                var unique = slug;
                for (var i = 1; !anchors.Add(unique); i++) unique = $"{slug}-{i}";
            }
            foreach (Match id in HtmlId().Matches(text)) anchors.Add(id.Groups["id"].Value);
        }
        return anchors;
    }

    /// <summary>Repository paths in backticks or in a command, without a line number. Build output and paths with a
    /// placeholder in them are left out.</summary>
    public IEnumerable<(int Line, string Path)> NamedPaths() =>
        InBackticks().Where(code => RepositoryPath().IsMatch(code.Text)).Select(code => (code.Line, Path: Regex.Replace(code.Text, @":[\d-]+$", "")))
            .Concat(_fenced.SelectMany(line => PathInCommand().Matches(line.Text).Select(match => (line.Line, Path: match.Value))))
            .Select(path => (path.Line, Path: path.Path.TrimEnd('/', '.')))
            .Where(path => !path.Path.Contains("/bin", StringComparison.Ordinal) && !path.Path.Contains("X.Y.Z", StringComparison.Ordinal));

    /// <summary>Type and member names in backticks, one entry for each part of a dotted name.</summary>
    public IEnumerable<(int Line, string Name)> NamedCode() =>
        InBackticks().Where(code => CodeName().IsMatch(code.Text)).SelectMany(code => code.Text.Split('.').Select(part => (code.Line, part)));

    private IEnumerable<(int Line, string Text)> InBackticks() =>
        _prose.SelectMany(line => Code().Matches(line.Text).Select(match => (line.Line, match.Groups["code"].Value)));

    private string Slug(string title)
    {
        var plain = Regex.Replace(title.Replace("`", ""), @"\[([^\]]*)\]\([^)]*\)", "$1").ToLowerInvariant();
        return Regex.Replace(plain, @"[^\w\- ]", "").Replace(' ', '-');
    }
}
