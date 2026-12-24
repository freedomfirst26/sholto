using Sholto.App.Library.SetLists;
using Sholto.App.SetLists;
using Sholto.App.Transitions;
using Sholto.Data.Transitions;
using Sholto.Data.Cues;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

/// <summary>The three analysed songs of the set lists worked example, and sets and joins made of them.</summary>
internal sealed class HarbourFriday
{
    public HarbourFriday()
    {
        PressureSystems = Song(1, "Pressure Systems", 124.0, 184);
        LowTide = Song(2, "Low Tide", 124.5, 192);
        GlassHarbour = Song(3, "Glass Harbour", 125.0, 184);
    }

    public SongProfile PressureSystems { get; }
    public SongProfile LowTide { get; }
    public SongProfile GlassHarbour { get; }

    public SetListOptions Options { get; } = new();

    public JoinCheck Check() => new(new JoinLengths(new AutoLength(Microsoft.Extensions.Options.Options.Create(new TransitionOptions()))), Microsoft.Extensions.Options.Options.Create(Options));

    public SetListDetailFactory Details() => new(Check(), Microsoft.Extensions.Options.Options.Create(Options));

    /// <summary>A set of these songs in order; entry n of the list has the id <see cref="Entry"/>(n).</summary>
    public StoredSetList Set(IReadOnlyList<SongProfile> songs, params StoredSetJoin[] joins) =>
        new(Guid.Parse("cccccccc-0000-0000-0000-000000000001"), "Harbour Friday", 2, DateTime.UnixEpoch, DateTime.UnixEpoch,
            [.. songs.Select((song, i) => new StoredSetEntry(Entry(i), song.TrackId, "/stored/" + song.Title, song.Title, "stored artist", 300))], joins);

    /// <summary>A join from entry <paramref name="from"/> to the one after it, saved on the grids the songs have here.</summary>
    public StoredSetJoin Join(int from, SongProfile a, SongProfile b, int fromBar, int toBar, int length = 16) =>
        new(Entry(from), Entry(from + 1), fromBar, toBar, Settings((TransitionLength)length), SecondsAt(a, fromBar), SecondsAt(b, toBar), a.Bpm, b.Bpm, "note");

    public SetListDetail Read(StoredSetList set, params SongProfile[] songs) =>
        Details().Create(set, songs.DistinctBy(song => song.TrackId).ToDictionary(song => song.TrackId));

    /// <summary>This length, every stem stays.</summary>
    public TransitionSettings Settings(TransitionLength length) =>
        new(length, TransitionStemMove.Switch, new TransitionDeckSettings(true, true, true), new TransitionDeckSettings(true, true, true));

    public Guid Entry(int index) => new(index + 1, 0, 0, new byte[8]);

    private double SecondsAt(SongProfile song, int bar) => song.FirstDownbeatSec + bar * song.BarPeriodSec;

    private SongProfile Song(int number, string title, double bpm, int bars) =>
        new(Guid.Parse($"aaaaaaaa-0000-0000-0000-{number:D12}"), SongProfileState.Ready)
        {
            FilePath = "/music/" + title,
            Title = title,
            Artist = "artist",
            Bpm = bpm,
            FirstDownbeatSec = 2.5,
            BarPeriodSec = 240 / bpm,
            TotalBars = bars,
            DurationSec = 2.5 + bars * 240 / bpm,
            PhraseGrid = new DeckPhraseGrid(0, 8),
        };
}
