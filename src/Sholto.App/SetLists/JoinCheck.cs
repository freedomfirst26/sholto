using Microsoft.Extensions.Options;
using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="IJoinCheck"/>
/// <remarks>The saved bar is the anchor and the saved seconds and BPM check it. When a grid moved by whole bars the bar
/// follows the seconds; when it moved by part of a bar, or the tempo changed, the join keeps its saved bars and needs a
/// check. This judges one join by itself: overlaps and tempo are the set's business.</remarks>
public sealed class JoinCheck(IOptions<SetListOptions> options) : IJoinCheck
{
    private readonly SetListOptions _options = options.Value;

    public JoinReading Read(StoredSetJoin join, SongProfile from, SongProfile to)
    {
        if (from.BlocksJoinTo(to) is { } blocked) return AsSaved(join, blocked);
        if (BarToday(from, join.FromSec, join.FromBpm) is not { } fromBar || BarToday(to, join.ToSec, join.ToBpm) is not { } toBar)
            return AsSaved(join, JoinState.NeedsCheck);
        bool pastEnd = from.RunsOut(fromBar, join.LengthBars) || to.RunsOut(toBar, join.LengthBars);
        return new JoinReading(fromBar, toBar, pastEnd ? JoinState.PastEnd : JoinState.Ready);
    }

    public string? Problem(SetJoinDraft draft, SongProfile from, SongProfile to)
    {
        if (draft.Clear) return null;
        if ((SongProblem(from) ?? SongProblem(to)) is { } song) return song;
        if (draft.FromBar < 0) return $"{NameOf(from)}: leaving at bar {draft.FromBar}; bars count from 0";
        if (draft.ToBar < 0) return $"{NameOf(to)}: entering at bar {draft.ToBar}; bars count from 0";
        if (draft.LengthBars < _options.MinLengthBars || draft.LengthBars > _options.MaxLengthBars)
            return $"{NameOf(from)} to {NameOf(to)}: a join is {_options.MinLengthBars} to {_options.MaxLengthBars} bars long, not {draft.LengthBars}";
        if (from.RunsOut(draft.FromBar, draft.LengthBars)) return PastEnd(from, "leaving", draft.FromBar, draft.LengthBars);
        if (to.RunsOut(draft.ToBar, draft.LengthBars)) return PastEnd(to, "entering", draft.ToBar, draft.LengthBars);
        if (draft.Note.Length > _options.MaxNoteLength)
            return $"{NameOf(from)} to {NameOf(to)}: the note has {draft.Note.Length} characters; {_options.MaxNoteLength} is the most";
        return null;
    }

    private JoinReading AsSaved(StoredSetJoin join, JoinState state) => new(join.FromBar, join.ToBar, state);

    /// <summary>The bar at the saved time on today's grid; null when the grid moved off it, or it is now before the first downbeat.</summary>
    private int? BarToday(SongProfile song, double savedSec, double savedBpm)
    {
        double now = (savedSec - song.FirstDownbeatSec) / song.BarPeriodSec;
        int bar = (int)Math.Round(now, MidpointRounding.AwayFromZero);
        bool moved = Math.Abs(now - bar) > _options.JoinMovedToleranceBars
                  || Math.Abs(song.Bpm / savedBpm - 1) > _options.BpmChangedFraction;
        return moved || bar < 0 ? null : bar;
    }

    private string? SongProblem(SongProfile song) => song.BlocksJoins() switch
    {
        JoinState.SongMissing => $"{NameOf(song)}: the song's file is missing",
        JoinState.NeedsAnalysis => $"{NameOf(song)} has no analysis; analyse it first with analyze_songs",
        _ => null,
    };

    private string PastEnd(SongProfile song, string doing, int bar, int lengthBars) =>
        $"{NameOf(song)} has {song.TotalBars} bars; {doing} at {bar} over {lengthBars} bars runs past its end";

    private string NameOf(SongProfile song) => song.Title.Length > 0 ? song.Title : $"song {song.TrackId}";
}
