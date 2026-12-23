using Sholto.Data.Cues;
using Sholto.Data.Library;

namespace Sholto.Data.SetLists;

/// <summary>What is known about one song without loading it into a deck. The grid, sections and vocals are filled only
/// when <paramref name="State"/> is <see cref="SongProfileState.Ready"/>.</summary>
public sealed record SongProfile(Guid TrackId, SongProfileState State)
{
    public string FilePath { get; init; } = "";
    public string Title { get; init; } = "";
    public string Artist { get; init; } = "";
    public double DurationSec { get; init; }

    /// <summary>The grid's tempo.</summary>
    public double Bpm { get; init; }

    /// <summary>The DJ's half/double choice: a deck plays the song at <see cref="Bpm"/> times this.</summary>
    public double BpmMultiplier { get; init; } = 1.0;
    public KeyRef? Key { get; init; }
    public double? LoudnessLufs { get; init; }
    public double FirstDownbeatSec { get; init; }
    public double BarPeriodSec { get; init; }
    public int TotalBars { get; init; }
    public DeckPhraseGrid PhraseGrid { get; init; }
    public IReadOnlyList<SongProfileSection> Sections { get; init; } = [];

    /// <summary>Where the vocals are. Null: not known yet. Empty: scanned, none found.</summary>
    public IReadOnlyList<BarSpan>? VocalBars { get; init; }
}
