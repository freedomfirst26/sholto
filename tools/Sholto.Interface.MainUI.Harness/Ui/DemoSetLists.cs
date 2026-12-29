using Sholto.Data.Cues;
using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;
using Kind = Sholto.Data.Decks.DeckSectionKind;

namespace Sholto.Interface.MainUI.Harness.Ui;

/// <summary>Made-up sets, kept in memory, answering the bus as the App does: the harness has no library database. The
/// first holds eight songs with a join of each common kind; an edit works, but a pair that has not met before is
/// unplanned. There while <c>SHOLTO_HARNESS_SETLISTS</c> is 1; the "SetLists" click target announces them. No set really
/// followed: "SetPlay:Armed" and the other stages publish what the App's player and conductor would say.</summary>
public sealed class DemoSetLists(IEventPublisher publisher, IAppThread appThread) :
    IQueryHandler<GetSetLists, Task<IReadOnlyList<SetListSummary>>>, IQueryHandler<GetSetList, Task<SetListDetail?>>,
    IQueryHandler<GetSongOverview, Task<SongOverview?>>,
    ICommandHandler<SaveSetList>, ICommandHandler<StartSetList>, ICommandHandler<StopSetList>, ICommandHandler<LoadNextSetSong>,
    ICommandHandler<SetJoins>
{
    // What Auto gives here; the real length comes from the App.
    private const int AutoBars = 16;

    private readonly IEventPublisher _publisher = publisher;
    private readonly IAppThread _appThread = appThread;
    private readonly DateTime _today = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
    private List<SetListDetail> _sets = [];

    /// <summary>The sets are saved, one after the other, as when Claude has made them. A song of the first set
    /// that a deck holds, by its title, takes that file, so the decks show its join.</summary>
    public void Announce(IReadOnlyList<string?> onDecks)
    {
        _sets = [Mixed("Harbour Friday"), Repeated("Warm Up", 12, JoinState.Ready), Repeated("Peak Hour", 16, JoinState.Unplanned)];
        _sets[0] = _sets[0] with { Songs = [.. _sets[0].Songs.Select(place =>
            OnDeck(place, onDecks.FirstOrDefault(file => file?.EndsWith($" - {place.Song.Title}.mp3", StringComparison.Ordinal) == true)))] };
        foreach (var set in _sets) _publisher.Publish(new SetListsChanged(set.Id, set.Revision, Deleted: false));
    }

    public Task<IReadOnlyList<SetListSummary>> Handle(in GetSetLists query) =>
        Task.FromResult<IReadOnlyList<SetListSummary>>([.. _sets.Select(set => new SetListSummary(set.Id, set.Name, set.Revision, set.Songs.Count,
            set.Songs.Count(place => place.ToNext is { LengthBars: > 0 }), set.UpdatedAt))]);

    public Task<SetListDetail?> Handle(in GetSetList query)
    {
        var id = query.SetListId;
        return Task.FromResult(_sets.Find(set => set.Id == id));
    }

    /// <summary>A made-up waveform that follows the song's sections: full drops, thin breakdowns.</summary>
    public Task<SongOverview?> Handle(in GetSongOverview query)
    {
        var id = query.TrackId;
        int columns = query.Columns;
        var song = _sets.SelectMany(set => set.Songs).Select(place => place.Song).FirstOrDefault(song => song.TrackId == id);
        if (song is not { TotalBars: > 0 }) return Task.FromResult<SongOverview?>(null);
        var noise = new Random(song.Title.Length);
        var overview = new SongOverview(new float[columns], new float[columns], new float[columns]);
        for (int i = 0; i < columns; i++)
        {
            int bar = i * song.TotalBars / columns;
            var section = song.Sections.First(section => bar < section.StartBar + section.Bars);
            float energy = section.Energy / 10f;
            bool thin = section.Kind == Kind.Breakdown;
            overview.Low[i] = energy * (thin ? 0.45f : 1) * (0.72f + 0.28f * noise.NextSingle());
            overview.Mid[i] = (thin ? 0.75f : energy * 0.62f) * (0.7f + 0.3f * noise.NextSingle());
            overview.High[i] = energy * (0.55f + 0.45f * noise.NextSingle());
        }
        return Task.FromResult<SongOverview?>(overview);
    }

    public void Handle(in SaveSetList command)
    {
        var save = command;
        _appThread.Post(() => Save(save));
    }

    public void Handle(in StartSetList command) => Play(SetPlayStage.LoadNext, SetPlayReason.None, null, null);

    public void Handle(in LoadNextSetSong command) => Play(SetPlayStage.Planned, SetPlayReason.None, null, null);

    public void Handle(in StopSetList command)
    {
        _publisher.Publish(new SetPlayChanged(Guid.Empty, SetPlayStage.Off, SetPlayReason.None, Guid.Empty, -1, Guid.Empty, -1, 0));
        _publisher.Publish(new TransitionChanged(TransitionStage.Idle, -1, -1, 0, 0, 0, 0, 0, false, TransitionRefusal.None));
    }

    /// <summary>The first set as it stands with its third song on deck 1 and its fourth on deck 2 (the last song alone when
    /// Finished). The two songs take the files the decks hold, so the playhead shows. Answers the bar each deck would be on.</summary>
    public (int Deck1, int Deck2) Play(SetPlayStage stage, SetPlayReason why, string? onDeck1, string? onDeck2)
    {
        const int at = 2;
        var set = _sets[0];
        var songs = set.Songs.ToArray();
        songs[at] = OnDeck(songs[at], onDeck1);
        songs[at + 1] = OnDeck(songs[at + 1], onDeck2);
        _sets[0] = set = set with { Revision = set.Revision + 1, Songs = songs };
        _publisher.Publish(new SetListsChanged(set.Id, set.Revision, Deleted: false));

        var join = songs[at].ToNext!;
        var bars = stage switch { SetPlayStage.LoadNext or SetPlayStage.Planned => 96, SetPlayStage.Armed => 6, SetPlayStage.Running => 9, _ => 0 };
        var transition = stage switch
        {
            SetPlayStage.Armed => TransitionStage.Armed, SetPlayStage.Running => TransitionStage.Running, _ => TransitionStage.Idle,
        };
        _publisher.Publish(new TransitionChanged(transition, 0, 1, join.FromBar, join.ToBar, join.LengthBars, bars, 0, true, TransitionRefusal.None));
        _publisher.Publish(stage == SetPlayStage.Finished
            ? new SetPlayChanged(set.Id, stage, why, songs[^1].EntryId, 0, Guid.Empty, -1, 0)
            : new SetPlayChanged(set.Id, stage, why, songs[at].EntryId, 0, songs[at + 1].EntryId, 1, bars));
        return stage == SetPlayStage.Running ? (join.FromBar + join.LengthBars - bars, join.ToBar + join.LengthBars - bars) : (join.FromBar - bars, join.ToBar);
    }

    private SetSong OnDeck(SetSong place, string? file) =>
        file is null ? place : place with { Song = place.Song with { FilePath = file } };

    public void Handle(in SetJoins command)
    {
        var joins = command;
        _appThread.Post(() => Plan(joins));
    }

    private void Plan(SetJoins command)
    {
        var at = _sets.FindIndex(set => set.Id == command.SetListId);
        if (at < 0) return;
        var old = _sets[at];
        var songs = old.Songs.Select(place => command.Joins.FirstOrDefault(draft => draft.FromEntryId == place.EntryId) is { } draft
            ? place with
            {
                ToNext = place.ToNext! with
                {
                    State = JoinState.Ready, FromBar = draft.FromBar, ToBar = draft.ToBar, Settings = draft.Settings, Note = draft.Note,
                    LengthBars = draft.Settings.Length == TransitionLength.Auto ? AutoBars : (int)draft.Settings.Length,
                },
            }
            : place).ToArray();
        _sets[at] = old with { Revision = old.Revision + 1, Songs = songs };
        _publisher.Publish(new SetListWriteFinished(command.RequestId, SetListWriteResult.Saved, "", _sets[at]));
        _publisher.Publish(new SetListsChanged(old.Id, _sets[at].Revision, Deleted: false));
    }

    private void Save(SaveSetList save)
    {
        var at = _sets.FindIndex(set => set.Id == save.SetListId);
        if (at < 0 || save.Songs is null) return;
        var old = _sets[at];
        var places = save.Songs.Select(draft => old.Songs.First(place => place.EntryId == draft.EntryId)).ToList();
        var songs = places.Select((place, i) => place with { ToNext = i + 1 < places.Count ? Join(place, places[i + 1]) : null }).ToArray();
        _sets[at] = old with { Revision = old.Revision + 1, Songs = songs };
        _publisher.Publish(new SetListWriteFinished(save.RequestId, SetListWriteResult.Saved, "", _sets[at]));
        _publisher.Publish(new SetListsChanged(old.Id, _sets[at].Revision, Deleted: false));
    }

    private SetJoin Join(SetSong from, SetSong to) => from.ToNext is { } join && join.ToEntryId == to.EntryId
        ? join
        : new SetJoin(from.EntryId, to.EntryId, JoinState.Unplanned);

    private SetListDetail Mixed(string name)
    {
        SongProfile[] songs =
        [
            Song("Pressure Systems", "Delta Fold", 9, false, 124.0, 342,
                (Kind.Intro, 32), (Kind.Drop, 48), (Kind.Breakdown, 16), (Kind.Build, 8), (Kind.Drop, 48), (Kind.Outro, 32)),
            Song("Low Tide", "Lumen Society", 9, false, 124.5, 365,
                (Kind.Intro, 32), (Kind.Section, 16), (Kind.Drop, 32), (Kind.Breakdown, 24), (Kind.Build, 8), (Kind.Drop, 48), (Kind.Outro, 32)),
            Song("Glass Harbour", "Oblique Strategy", 4, false, 125.0, 351,
                (Kind.Intro, 16), (Kind.Drop, 48), (Kind.Breakdown, 32), (Kind.Build, 8), (Kind.Drop, 48), (Kind.Outro, 32)),
            Song("Night Ferry", "Aurelia Vance", 4, false, 126.0, 380,
                (Kind.Intro, 32), (Kind.Build, 8), (Kind.Drop, 48), (Kind.Breakdown, 24), (Kind.Build, 8), (Kind.Drop, 48), (Kind.Outro, 32)),
            Song("Paper Satellites", "Faultline Radio", 11, false, 126.0, 336,
                (Kind.Intro, 32), (Kind.Drop, 40), (Kind.Breakdown, 24), (Kind.Build, 8), (Kind.Drop, 40), (Kind.Outro, 32)),
            Song("Copper Wire", "Iris Kade", 11, false, 127.0, 371,
                (Kind.Intro, 32), (Kind.Section, 16), (Kind.Drop, 48), (Kind.Breakdown, 16), (Kind.Build, 8), (Kind.Drop, 40), (Kind.Outro, 32)),
            Song("Signal Lost", "Kessa", 1, true, 136.0, 328,
                (Kind.Intro, 16), (Kind.Drop, 64), (Kind.Breakdown, 16), (Kind.Build, 8), (Kind.Drop, 48), (Kind.Outro, 32)),
            Song("Afterimage", "Tarn", 6, false, 128.0, 404) with { State = SongProfileState.NeedsAnalysis },
        ];
        (JoinState State, int Leave, int Enter, TransitionLength? Length)[] joins =
        [
            (JoinState.Ready, 152, 16, TransitionLength.Sixteen), (JoinState.Ready, 160, 0, TransitionLength.Auto), (JoinState.Ready, 152, 16, TransitionLength.Sixteen),
            (JoinState.Ready, 168, 16, TransitionLength.Eight), (JoinState.Ready, 144, 16, TransitionLength.Sixteen), (JoinState.TempoTooFar, 160, 0, TransitionLength.Sixteen),
            (JoinState.NeedsAnalysis, 0, 0, null),
        ];
        return Set(name, songs, joins, 2530);
    }

    private SetListDetail Repeated(string name, int count, JoinState state)
    {
        var songs = Enumerable.Range(1, count).Select(i => Song($"Demo Song {i}", "Demo Artist", i % 12, i % 2 == 0, 120 + i * 0.5, 300 + i * 7,
            (Kind.Intro, 32), (Kind.Drop, 48), (Kind.Breakdown, 24), (Kind.Drop, 40), (Kind.Outro, 32)));
        TransitionLength? length = state == JoinState.Ready ? TransitionLength.Sixteen : null;
        return Set(name, [.. songs], [.. Enumerable.Repeat((state, 144, 0, length), count - 1)], count * 300);
    }

    private SetListDetail Set(string name, SongProfile[] songs, (JoinState State, int Leave, int Enter, TransitionLength? Length)[] joins, double seconds)
    {
        var every = new TransitionDeckSettings(Drums: true, Vocals: true, Instrumental: true);
        // The fourth join drops the outgoing vocals, so the pencil has something to show.
        TransitionDeckSettings Out(int join) => join == 3 ? every with { Vocals = false } : every;
        var ids = songs.Select(_ => Guid.NewGuid()).ToArray();
        var places = songs.Select((song, i) => new SetSong(ids[i], song, i == joins.Length
            ? null
            : new SetJoin(ids[i], ids[i + 1], joins[i].State)
            {
                FromBar = joins[i].Leave, ToBar = joins[i].Enter,
                LengthBars = joins[i].Length switch { null => 0, TransitionLength.Auto => AutoBars, { } length => (int)length },
                Settings = joins[i].Length is { } planned ? new TransitionSettings(planned, TransitionStemMove.Switch, Out(i), every) : default,
            })).ToArray();
        return new SetListDetail(Guid.NewGuid(), name, 1, _today, places, seconds, 0);
    }

    /// <summary>The grid is stretched to the song's length, so the strips fill their width.</summary>
    private SongProfile Song(string title, string artist, int pitchClass, bool major, double bpm, double seconds,
        params (Kind Kind, int Bars)[] parts)
    {
        var sections = new List<SongProfileSection>();
        int bars = 0;
        foreach (var (kind, length) in parts)
        {
            sections.Add(new SongProfileSection(kind, bars, length, Energy(kind)));
            bars += length;
        }
        return new SongProfile(Guid.NewGuid(), SongProfileState.Ready)
        {
            FilePath = $"/home/demo/Music/{title}.mp3", Title = title, Artist = artist, Bpm = bpm, DurationSec = seconds,
            Key = new KeyRef(pitchClass, major), TotalBars = bars, BarPeriodSec = bars > 0 ? seconds / bars : 0, Sections = sections,
            PhraseGrid = new DeckPhraseGrid(0, 8),
        };
    }

    private int Energy(Kind kind) => kind switch
    {
        Kind.Drop => 10,
        Kind.Section => 7,
        Kind.Build => 6,
        Kind.Breakdown => 3,
        _ => 5,
    };
}
