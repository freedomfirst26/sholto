using System.Text;
using Microsoft.Extensions.Options;
using Sholto.Data.Library;
using Sholto.App.Library.Rekordbox;

namespace Sholto.App.Browsing.Rekordbox;

/// <inheritdoc cref="IRekordboxTrackMatcher"/>
/// <remarks>Paths are compared as Unicode NFC strings with <c>/</c> separators, so a Windows or macOS path can match a
/// Linux one when the drive is mounted elsewhere.</remarks>
public sealed class RekordboxTrackMatcher(IOptions<RekordboxImportOptions> options) : IRekordboxTrackMatcher
{
    private readonly double _durationToleranceSec = options.Value.DurationToleranceSec;
    private readonly string[] _discFolderWords = options.Value.DiscFolderWords;

    public IReadOnlyList<RekordboxMatch> Match(IReadOnlyList<RekordboxTrack> tracks, IReadOnlyList<TrackSummary> catalog)
    {
        var entries = catalog.Select(s => new Entry(s, Normalise(s.FilePath))).ToList();
        var exact = new Dictionary<string, Entry>(StringComparer.Ordinal);
        var ignoreCase = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        var byName = new Dictionary<string, List<Entry>>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in entries)
        {
            exact.TryAdd(e.Path, e);
            ignoreCase.TryAdd(e.Path, e);
            var name = e.Folders[^1];
            if (!byName.TryGetValue(name, out var list)) byName[name] = list = [];
            list.Add(e);
        }

        return tracks.Select(t => Find(t, exact, ignoreCase, byName)).ToList();
    }

    private RekordboxMatch Find(RekordboxTrack track, Dictionary<string, Entry> exact, Dictionary<string, Entry> ignoreCase,
        Dictionary<string, List<Entry>> byName)
    {
        var path = Normalise(track.Location);
        if (exact.TryGetValue(path, out var hit) || ignoreCase.TryGetValue(path, out hit)) return Found(hit);

        var parts = Split(path);
        if (parts.Length == 0 || !byName.TryGetValue(parts[^1], out var candidates)) return NotFound();

        var scored = candidates.Select(c => (Entry: c, Score: TrailingFolders(parts, c.Folders))).ToList();
        var best = scored.Max(s => s.Score);
        var top = scored.Where(s => s.Score == best).Select(s => s.Entry).ToList();
        // The file name alone proves nothing ("01 Intro.mp3"), nor does a disc folder every album has ("CD1"): with no
        // other folder in common, the length decides.
        if (top.Count == 1 && parts[^(best + 1)..^1].Any(folder => !IsDiscFolder(folder))) return Found(top[0]);

        var byLength = top.Where(c => Math.Abs(c.Summary.Duration.TotalSeconds - track.TotalTimeSec) <= _durationToleranceSec).ToList();
        return byLength.Count == 1 ? Found(byLength[0]) : NotFound();
    }

    // Equal folder names counted back from the file's own folder (the file name itself already matched).
    private int TrailingFolders(string[] a, string[] b)
    {
        var n = 0;
        for (int i = a.Length - 2, j = b.Length - 2; i >= 0 && j >= 0; i--, j--)
        {
            if (!string.Equals(a[i], b[j], StringComparison.OrdinalIgnoreCase)) break;
            n++;
        }
        return n;
    }

    // "CD1", "Disc 2", "disk_03" or a bare "CD": a disc word, then at most separators and a number.
    private bool IsDiscFolder(string folder) => _discFolderWords.Any(word =>
        folder.StartsWith(word, StringComparison.OrdinalIgnoreCase)
        && folder.AsSpan(word.Length).TrimStart(" -_.#").TrimEnd("0123456789 ").IsEmpty);

    private RekordboxMatch Found(Entry e) => new(e.Summary.TrackId, e.Summary.FilePath);

    private RekordboxMatch NotFound() => new(null, "");

    private string Normalise(string path) => path.Replace('\\', '/').Normalize(NormalizationForm.FormC);

    private string[] Split(string path) => path.Split('/', StringSplitOptions.RemoveEmptyEntries);

    private sealed class Entry
    {
        public Entry(TrackSummary summary, string path)
        {
            Summary = summary;
            Path = path;
            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            Folders = parts.Length == 0 ? [""] : parts;
        }

        public TrackSummary Summary { get; }
        public string Path { get; }
        /// <summary>The path's parts, the file name last.</summary>
        public string[] Folders { get; }
    }
}
