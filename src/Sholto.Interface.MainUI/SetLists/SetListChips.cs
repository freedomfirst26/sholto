using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>The counts in the open set's header. Songs are counted for what a song lacks (analysis, its file), joins for
/// what a join lacks (a near enough tempo, a second look).</summary>
public sealed class SetListChips(SetListDetail set)
{
    private readonly SetListDetail _set = set;

    public int Songs => _set.Songs.Count;
    public int JoinsReady => Joins(JoinState.Ready);
    public int JoinsTotal => Math.Max(0, _set.Songs.Count - 1);
    public string JoinsText => $"{JoinsReady}/{JoinsTotal}";
    public bool HasJoins => JoinsTotal > 0;
    public int Tempo => Joins(JoinState.TempoTooFar);
    public bool HasTempo => Tempo > 0;
    public int Analyse => _set.Songs.Count(s => s.Song.State is SongProfileState.NeedsAnalysis or SongProfileState.Analyzing or SongProfileState.Failed);
    public bool HasAnalyse => Analyse > 0;
    public int Check => Joins(JoinState.NeedsCheck, JoinState.PastEnd, JoinState.Overlaps);
    public bool HasCheck => Check > 0;
    public int Missing => _set.Songs.Count(s => s.Song.State is SongProfileState.FileMissing or SongProfileState.Unknown);
    public bool HasMissing => Missing > 0;

    /// <summary>How long the set plays as planned: "42:10", or "1:02:10" from an hour up.</summary>
    public string Time
    {
        get
        {
            var time = TimeSpan.FromSeconds(Math.Round(_set.PlayedSeconds));
            return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm\\:ss}" : $"{time.Minutes}:{time.Seconds:00}";
        }
    }

    private int Joins(params JoinState[] states) => _set.Songs.Count(s => s.ToNext is { } join && states.Contains(join.State));
}
