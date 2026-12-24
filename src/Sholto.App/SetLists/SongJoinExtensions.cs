using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>What a song by itself means for a join it is part of.</summary>
internal static class SongJoinExtensions
{
    /// <summary>What keeps the song out of any join: <see cref="JoinState.SongMissing"/> or
    /// <see cref="JoinState.NeedsAnalysis"/>. Null when the song has a grid to work with.</summary>
    public static JoinState? BlocksJoins(this SongProfile song) => song.State switch
    {
        SongProfileState.FileMissing or SongProfileState.Unknown => JoinState.SongMissing,
        SongProfileState.Ready when song.Bpm > 0 && song.BarPeriodSec > 0 => null,
        _ => JoinState.NeedsAnalysis,
    };

    /// <summary>The worse of what the two songs of a join bring; null when both have a grid.</summary>
    public static JoinState? BlocksJoinTo(this SongProfile from, SongProfile to) =>
        (from.BlocksJoins(), to.BlocksJoins()) switch
        {
            ({ } a, { } b) => a < b ? a : b,
            var (a, b) => a ?? b,
        };

    /// <summary>The DJ's half/double choice for the song's BPM number: 0.5, 1 or 2.</summary>
    public static double Correction(this SongProfile song) => song.BpmMultiplier > 0 ? song.BpmMultiplier : 1;

    /// <summary>True when <paramref name="lengthBars"/> bars from <paramref name="bar"/> run past the song's last bar.</summary>
    public static bool RunsOut(this SongProfile song, int bar, int lengthBars) => (long)bar + lengthBars > song.TotalBars;
}
