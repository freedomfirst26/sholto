using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>Known traps, each with the reason and the way round it in the failure. Add a line here instead of writing
/// "never use X" in a document.</summary>
public sealed class BannedCodeTests
{
    private readonly BannedCode[] _banned =
    [
        new(new Regex(@"Cache\s*=\s*(?:SqliteCacheMode\.)?Shared"),
            "SQLite's shared cache locks whole tables and fails at once with SQLITE_LOCKED, which busy_timeout does not retry.",
            "leave the cache mode alone: WAL and busy_timeout (SqlitePragmaInterceptor) handle concurrent writers."),
        new(new Regex(@"\bICustomDrawOperation\b"),
            "Skia draw operations have repeatedly failed to show in nested layouts.",
            "draw with plain DrawingContext primitives in Render.",
            "WaveformBlitOperation.cs"),
        new(new Regex(@"\bIOptions(?:Monitor|Snapshot)<"),
            "Options are read once, when an object is built; Sholto never reloads them.",
            "take IOptions<XOptions> in the constructor and keep its .Value in a field."),
    ];

    private readonly SourceFiles _sources = new();
    private readonly CodeLines _lines = new();

    [Fact]
    public void No_known_trap_is_back_in_the_code()
    {
        var root = _sources.RepoRoot();
        var problems = _sources.All().SelectMany(path => Problems(Path.GetFileName(path), Path.GetRelativePath(root, path), File.ReadAllText(path))).ToList();

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("Any.cs", "new SqliteConnectionStringBuilder { Cache = SqliteCacheMode.Shared };", 1)]
    [InlineData("Any.cs", "$\"Data Source={path};Cache=Shared\"", 1)]
    [InlineData("Any.cs", "public sealed class Glow : ICustomDrawOperation", 1)]
    [InlineData("WaveformBlitOperation.cs", "public sealed class WaveformBlitOperation : ICustomDrawOperation", 0)]
    [InlineData("Any.cs", "public Deck(IOptionsMonitor<LoopOptions> options)", 1)]
    [InlineData("Any.cs", "// No Cache=Shared: it locks tables", 0)]
    public void A_planted_trap_is_found(string file, string code, int problems) =>
        Assert.Equal(problems, Problems(file, file, code).Count());

    private IEnumerable<string> Problems(string file, string where, string text) =>
        from line in _lines.Of(text)
        from banned in _banned
        where banned.Pattern.IsMatch(line.Text) && !banned.Allowed.Contains(file)
        select $"{where}:{line.Number}: {banned.Pattern.Match(line.Text).Value}. {banned.Why}\n  Instead: {banned.Instead}";
}
