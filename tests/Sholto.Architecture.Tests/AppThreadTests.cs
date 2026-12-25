using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>The headless core runs on one thread, the app thread, and needs no locks. The listed files are the exceptions:
/// each shares something with a background thread.</summary>
public sealed partial class AppThreadTests
{
    private readonly ShrinkingBaseline _baseline = new(
        "Sholto.App runs on one thread (the app thread) and takes no locks.",
        "work that finishes on another thread hands its result over with IAppThread.Post; then only the app thread touches the state.",
        "HintCounter.cs",
        "PersistedChoice.cs",
        "ResourceMonitor.cs",
        "Session.cs",
        "SettingsRestorer.cs",
        "SongProfileCache.cs",
        "TutorialProgressStore.cs");

    private readonly SourceFiles _sources = new();
    private readonly CodeLines _lines = new();

    [GeneratedRegex(@"\block\s*\(|\bMonitor\.(?:Try)?Enter\b|\bSemaphoreSlim\b|\bMutex\b|\bReaderWriterLockSlim\b|\bnew\s+Lock\s*\(|\bLock\s+_\w+")]
    private static partial Regex Locking();

    [Fact]
    public void The_core_takes_no_new_locks()
    {
        var core = Path.Combine(_sources.RepoRoot(), "src", "Sholto.App") + Path.DirectorySeparatorChar;
        var found = _sources.All()
            .Where(path => path.StartsWith(core, StringComparison.Ordinal))
            .SelectMany(path => LocksIn(File.ReadAllText(path)).Select(line => (Path.GetFileName(path), $"{Path.GetRelativePath(_sources.RepoRoot(), path)}:{line}")))
            .ToList();

        var problem = _baseline.Problem(found);

        Assert.True(problem is null, problem);
    }

    [Theory]
    [InlineData("lock (_gate) _count++;", 1)]
    [InlineData("private readonly SemaphoreSlim _turn = new(1, 1);", 1)]
    [InlineData("private readonly Lock _gate = new();", 1)]
    [InlineData("if (deck.IsBlock(3)) Unlock(deck);", 0)]
    [InlineData("// lock (_gate) is not needed here", 0)]
    public void A_planted_lock_is_found(string code, int hits) => Assert.Equal(hits, LocksIn(code).Count());

    private IEnumerable<int> LocksIn(string text) => _lines.Of(text).Where(line => Locking().IsMatch(line.Text)).Select(line => line.Number);
}
