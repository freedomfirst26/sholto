using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>The documents may only name things that exist: links, headings, files and code. A rename that forgets the
/// documents fails here.</summary>
public sealed partial class DocumentationTests
{
    // Records of the past and lists of ideas: they may name what is gone or not there yet.
    private readonly string[] _notChecked = ["CHANGELOG.md", "TODO.md", "red-team-log.md", "docs/const-audit.md"];

    private readonly SourceFiles _sources = new();

    [GeneratedRegex(@"[A-Za-z_]\w+")]
    private static partial Regex Word();

    [Fact]
    public void Every_link_and_heading_link_leads_somewhere()
    {
        var problems = Documents().SelectMany(document => new MarkdownText(File.ReadAllText(document)).LocalLinks()
            .Select(link => (link.Line, Problem: LinkProblem(document, link.To)))
            .Where(link => link.Problem is not null)
            .Select(link => $"  {Name(document)}:{link.Line}: {link.Problem}")).ToList();

        Assert.True(problems.Count == 0, "Links that lead nowhere. Fix the link, or the heading it names:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_repository_path_named_in_a_document_exists()
    {
        var root = _sources.RepoRoot();
        var problems = Documents().SelectMany(document => new MarkdownText(File.ReadAllText(document)).NamedPaths()
            .Where(path => !Path.Exists(Path.Combine(root, path.Path)))
            .Select(path => $"  {Name(document)}:{path.Line}: {path.Path}")).ToList();

        Assert.True(problems.Count == 0,
            "These documents name a file or folder that is not there. Fix: name its new place, or remove the sentence if it is no longer true:\n"
            + string.Join("\n", problems));
    }

    [Fact]
    public void Every_type_named_in_a_document_exists()
    {
        var known = CodeWords();
        var problems = Documents().SelectMany(document => new MarkdownText(File.ReadAllText(document)).NamedCode()
            .Where(name => !known.Contains(name.Name))
            .Select(name => $"  {Name(document)}:{name.Line}: {name.Name}")).ToList();

        Assert.True(problems.Count == 0,
            "These documents name code that is not there. Fix: use its new name, and check that the sentence is still true:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void The_solution_and_the_project_table_list_every_project()
    {
        var root = _sources.RepoRoot();
        var solution = File.ReadAllText(Path.Combine(root, "Sholto.slnx"));
        var table = File.ReadAllText(Path.Combine(root, "docs", "developers.md"));
        var projects = new[] { "src", "tests", "tools" }
            .SelectMany(area => Directory.GetFiles(Path.Combine(root, area), "*.csproj", SearchOption.AllDirectories))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .ToList();
        Assert.NotEmpty(projects);

        var problems = projects.Where(path => !solution.Contains($"\"{path}\"", StringComparison.Ordinal)).Select(path => $"  Sholto.slnx: {path}")
            .Concat(projects.Where(path => !path.StartsWith("tests/", StringComparison.Ordinal))
                .Select(path => path[..path.LastIndexOf('/')])
                .Where(folder => !table.Contains($"| `{folder}` |", StringComparison.Ordinal))
                .Select(folder => $"  the table in docs/developers.md: `{folder}`"))
            .ToList();

        Assert.True(problems.Count == 0, "Projects missing from a list. Fix: add each one to the place named:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Planted_dead_references_are_found()
    {
        var text = new MarkdownText("""
            # The `Deck` page
            ## Same
            ## Same
            See [home](https://example.com) and [the layers](architecture/README.md#the-layers).
            `src/Sholto.App/Gone.cs:12`, `src/<name>/X.cs`, `DeckSession.Load`, `Send`, `just test`
            ```bash
            dotnet build src/Sholto.Gone/Sholto.Gone.csproj
            ```
            """);

        Assert.Equal([(4, "architecture/README.md#the-layers")], text.LocalLinks());
        Assert.Contains("the-deck-page", text.Anchors());
        Assert.Contains("same-1", text.Anchors());
        Assert.Equal([(5, "src/Sholto.App/Gone.cs"), (7, "src/Sholto.Gone/Sholto.Gone.csproj")], text.NamedPaths());
        Assert.Equal([(5, "DeckSession"), (5, "Load")], text.NamedCode());
        Assert.Contains("no such file", LinkProblem(Path.Combine(_sources.RepoRoot(), "README.md"), "docs/gone.md"));
        Assert.Contains("no heading", LinkProblem(Path.Combine(_sources.RepoRoot(), "README.md"), "docs/install.md#gone"));
    }

    private string? LinkProblem(string document, string link)
    {
        var parts = link.Split('#', 2);
        var target = parts[0].Length == 0 ? document : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(document)!, Uri.UnescapeDataString(parts[0])));
        if (!Path.Exists(target)) return $"{link}: no such file";
        return parts.Length == 2 && target.EndsWith(".md", StringComparison.Ordinal) && !new MarkdownText(File.ReadAllText(target)).Anchors().Contains(parts[1])
            ? $"{link}: no heading #{parts[1]}"
            : null;
    }

    private List<string> Documents() =>
        Files("*.md").Where(path => !_notChecked.Contains(Name(path)) && !Name(path).StartsWith(".claude/skills/graphify/", StringComparison.Ordinal)).ToList();

    // Every word in the code and the build files, plus every file's own name.
    private HashSet<string> CodeWords()
    {
        var words = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in new[] { "*.cs", "*.axaml", "*.csproj", "*.props", "*.yml", "*.py", "*.sh", "*.js", "*.json" }.SelectMany(Files))
        {
            words.Add(Path.GetFileName(file).Split('.')[0]);
            foreach (Match word in Word().Matches(File.ReadAllText(file))) words.Add(word.Value);
        }
        return words;
    }

    private IEnumerable<string> Files(string pattern)
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 };
        return Directory.EnumerateFiles(_sources.RepoRoot(), pattern, options)
            .Where(path => !Name(path).Split('/').Any(part => part is "bin" or "obj" or ".git" or "node_modules" or "graphify-out" or "TestResults" or "worktrees"));
    }

    private string Name(string path) => Path.GetRelativePath(_sources.RepoRoot(), path).Replace('\\', '/');
}
