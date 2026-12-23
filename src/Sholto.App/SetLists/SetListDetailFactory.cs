using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListDetailFactory"/>
/// <remarks>Only joins between neighbours are shown; the rest are counted as separated. Each join is judged with both
/// songs at their own tempo, because a song settles back to it after every join. That tempo is the profile's BPM, which
/// must already include the DJ's half/double choice: nothing else here tells of it.</remarks>
public sealed class SetListDetailFactory(IJoinCheck joins, IOptions<SetListOptions> options) : ISetListDetailFactory
{
    private const double SecondsPerBarAtOneBpm = 240;   // 4 beats x 60 s

    private readonly IJoinCheck _joins = joins;
    private readonly SetListOptions _options = options.Value;

    public SetListDetail Create(StoredSetList set, IReadOnlyDictionary<Guid, SongProfile> songs)
    {
        var saved = set.Joins.ToDictionary(join => (join.FromEntryId, join.ToEntryId));
        var profiles = set.Entries.Select(entry => ProfileOf(entry, songs)).ToList();
        var rows = new List<SetSong>(profiles.Count);
        double playedSeconds = 0;
        int shown = 0;
        SetJoin? into = null;   // the planned join into the current song
        for (int i = 0; i < profiles.Count; i++)
        {
            SetJoin? next = null, planned = null;
            if (i + 1 < profiles.Count)
            {
                var pair = (set.Entries[i].Id, set.Entries[i + 1].Id);
                if (saved.TryGetValue(pair, out var join))
                {
                    next = planned = Judge(join, profiles[i], profiles[i + 1], into);
                    shown++;
                }
                else
                {
                    next = new SetJoin(pair.Item1, pair.Item2, profiles[i].BlocksJoinTo(profiles[i + 1]) ?? JoinState.Unplanned);
                }
            }
            rows.Add(new SetSong(set.Entries[i].Id, profiles[i], next));
            playedSeconds += PlayedSeconds(profiles[i], into, planned);
            into = planned;
        }
        return new SetListDetail(set.Id, set.Name, set.Revision, set.UpdatedAt, rows, playedSeconds, set.Joins.Count - shown);
    }

    /// <summary>The song's profile, named from the stored entry where the library does not know it any more.</summary>
    private SongProfile ProfileOf(StoredSetEntry entry, IReadOnlyDictionary<Guid, SongProfile> songs)
    {
        if (songs.TryGetValue(entry.TrackId, out var song) && song.State != SongProfileState.Unknown) return song;
        return new SongProfile(entry.TrackId, SongProfileState.FileMissing)
        {
            FilePath = entry.FilePath,
            Title = entry.Title,
            Artist = entry.Artist,
            DurationSec = entry.DurationSec,
        };
    }

    private SetJoin Judge(StoredSetJoin saved, SongProfile from, SongProfile to, SetJoin? into)
    {
        var reading = _joins.Read(saved, from, to);
        var join = new SetJoin(saved.FromEntryId, saved.ToEntryId, reading.State)
        {
            FromBar = reading.FromBar,
            ToBar = reading.ToBar,
            LengthBars = saved.LengthBars,
            Style = saved.Style,
            Note = saved.Note,
        };
        if (from.BlocksJoinTo(to) is not null) return join;

        double tempoChange = (from.Bpm / to.Bpm - 1) * 100;
        return join with
        {
            State = reading.State == JoinState.Ready ? StateInSet(reading.FromBar, into, tempoChange) : reading.State,
            TempoChangePercent = tempoChange,
            VocalsOverlap = VocalsOverlap(from, to, reading, saved.LengthBars),
            LeavesOnPhraseLine = IsPhraseLine(from, reading.FromBar),
            EntersOnPhraseLine = IsPhraseLine(to, reading.ToBar),
        };
    }

    /// <summary>What the rest of the set says about a join that is fine by itself.</summary>
    private JoinState StateInSet(int leaveBar, SetJoin? into, double tempoChangePercent)
    {
        if (into is not null && leaveBar < into.ToBar + into.LengthBars) return JoinState.Overlaps;
        return Math.Abs(tempoChangePercent) > _options.MaxTempoChangePercent ? JoinState.TempoTooFar : JoinState.Ready;
    }

    /// <summary>True when both songs sing on the same bar of the window; null when either song's vocals are not known.</summary>
    private bool? VocalsOverlap(SongProfile from, SongProfile to, JoinReading reading, int lengthBars)
    {
        if (from.VocalBars is not { } leaving || to.VocalBars is not { } entering) return null;
        for (int bar = 0; bar < lengthBars; bar++)
            if (Sings(leaving, reading.FromBar + bar) && Sings(entering, reading.ToBar + bar)) return true;
        return false;
    }

    private bool Sings(IReadOnlyList<BarSpan> vocals, int bar) =>
        vocals.Any(span => bar >= span.StartBar && bar < span.StartBar + span.Bars);

    private bool IsPhraseLine(SongProfile song, int bar) =>
        song.PhraseGrid.PhraseBars > 0 && new PhraseGrid(song.PhraseGrid.PhaseBar, song.PhraseGrid.PhraseBars).IsPhraseLine(bar);

    /// <summary>From the bar the song enters on to the bar it leaves on; a side without a plan is the song's start or end.
    /// A song without a grid counts with its whole length.</summary>
    private double PlayedSeconds(SongProfile song, SetJoin? into, SetJoin? outOf)
    {
        if (song.BlocksJoins() is not null) return song.DurationSec;
        int bars = (outOf?.FromBar ?? song.TotalBars) - (into?.ToBar ?? 0);
        return Math.Max(0, bars) * SecondsPerBarAtOneBpm / song.Bpm;
    }
}
