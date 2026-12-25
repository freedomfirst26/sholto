using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>Tunable values live in options classes that the Host registers in one place and that everyone reads once.</summary>
public sealed partial class OptionsConventionTests
{
    private readonly ShrinkingBaseline _unregistered = new(
        "An options class is registered in SholtoOptions (Sholto.Host), so the app and the Bench get the same values.",
        "add an IOptions<XOptions> property to src/Sholto.Host/Configuration/SholtoOptions.cs and hand that to the class that needs it.",
        "BatchAnalysisOptions",
        "CollapseToIconOptions",
        "CuePointOptions",
        "DeckLevelOptions",
        "ExternalToolOptions",
        "PhraseSectionOptions",
        "PlayheadExtrapolationOptions");

    // sholto-stems, sholto-setup and sholto-mcp are programs of their own, with their own composition roots.
    private readonly string[] _ownPrograms = ["Sholto.StemWorker", "Sholto.Setup", "Sholto.App.Setup", "Sholto.McpBridge", "Sholto.Host"];

    private readonly SourceFiles _sources = new();
    private readonly CodeLines _lines = new();

    [GeneratedRegex(@"\b(?:private|protected|internal|public)\s+(?:readonly\s+)?IOptions<(?<type>\w+)>\??\s+(?<name>\w+)")]
    private static partial Regex KeptOptions();

    [Fact]
    public void Options_are_read_once_when_an_object_is_built()
    {
        var problems = _sources.All()
            .Where(path => Project(path) != "Sholto.Host")
            .SelectMany(path => Kept(Path.GetFileName(path), File.ReadAllText(path))
                .Select(hit => $"  {Path.GetRelativePath(_sources.RepoRoot(), path)}:{hit.Line}: {hit.Text}"))
            .ToList();

        Assert.True(problems.Count == 0,
            "Options are read once, in the constructor, never per frame, per sample or on the audio thread. Only an XFactory may keep an IOptions<T>, to pass it on.\n"
            + "Fix: keep the value instead: private readonly XOptions _options = options.Value;\n" + string.Join("\n", problems));
    }

    [Theory]
    [InlineData("Deck.cs", "    private readonly IOptions<LoopOptions> _options = options;", 1)]
    [InlineData("Deck.cs", "    public IOptions<LoopOptions> Options { get; }", 1)]
    [InlineData("Deck.cs", "    private readonly LoopOptions _options = options.Value;", 0)]
    [InlineData("DeckFactory.cs", "    private readonly IOptions<LoopOptions> _options = options;", 0)]
    public void A_planted_kept_IOptions_is_found(string file, string code, int hits) => Assert.Equal(hits, Kept(file, code).Count());

    [Fact]
    public void Every_options_class_is_registered()
    {
        var options = _sources.All()
            .Where(path => path.EndsWith("Options.cs", StringComparison.Ordinal) && !_ownPrograms.Contains(Project(path)))
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path), path => path);
        var host = File.ReadAllText(Path.Combine(_sources.RepoRoot(), "src", "Sholto.Host", "Configuration", "SholtoOptions.cs"));

        var problem = _unregistered.Problem(Unregistered(host, options.ToDictionary(entry => entry.Key, entry => File.ReadAllText(entry.Value)))
            .Select(name => (name, Path.GetRelativePath(_sources.RepoRoot(), options[name])))
            .ToList());

        Assert.True(problem is null, problem);
    }

    [Fact]
    public void A_planted_unregistered_options_class_is_found()
    {
        var host = "public IOptions<ParentOptions> Parent { get; }";
        var texts = new Dictionary<string, string>
        {
            ["ParentOptions"] = "public sealed class ParentOptions { public ChildOptions Child { get; init; } = new(); }",
            ["ChildOptions"] = "public sealed class ChildOptions : BaseOptions;",
            ["BaseOptions"] = "public class BaseOptions;",
            ["LostOptions"] = "public sealed class LostOptions;",
        };

        Assert.Equal(["LostOptions"], Unregistered(host, texts));
    }

    // Registered means: named in SholtoOptions, or named by an options class that is (a device's options inside the
    // controller options, a shared base class).
    private List<string> Unregistered(string host, Dictionary<string, string> options)
    {
        var reached = new HashSet<string>(StringComparer.Ordinal);
        var next = new Queue<string>([host]);
        while (next.TryDequeue(out var text))
            foreach (var name in options.Keys.Where(name => Regex.IsMatch(text, $@"\b{name}\b") && reached.Add(name)))
                next.Enqueue(string.Join("\n", _lines.Of(options[name]).Select(line => line.Text)));

        return options.Keys.Where(name => !reached.Contains(name)).Order(StringComparer.Ordinal).ToList();
    }

    private IEnumerable<(int Line, string Text)> Kept(string file, string text) =>
        file.EndsWith("Factory.cs", StringComparison.Ordinal)
            ? []
            : _lines.Of(text).Where(line => KeptOptions().IsMatch(line.Text)).Select(line => (line.Number, line.Text.Trim()));

    private string Project(string path) => Path.GetRelativePath(Path.Combine(_sources.RepoRoot(), "src"), path).Split(Path.DirectorySeparatorChar)[0];
}
