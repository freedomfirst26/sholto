using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Harness.Ui;

/// <summary>Made-up sets, kept in memory, answering the bus as the App does: the harness has no library database. The
/// first holds eight songs with a join of each common kind; an edit works, but a pair that has not met before is
/// unplanned. There while <c>SHOLTO_HARNESS_SETLISTS</c> is 1; the "SetLists" click target announces them. No set really
/// plays: "SetPlay:Armed" and the other stages publish what the App's player and conductor would say.</summary>
public sealed class DemoSetLists(IEventPublisher publisher, IAppThread appThread) :
    IQueryHandler<GetSetLists, Task<IReadOnlyList<SetListSummary>>>, IQueryHandler<GetSetList, Task<SetListDetail?>>,
    ICommandHandler<SaveSetList>, ICommandHandler<StartSetList>, ICommandHandler<StopSetList>
{
    private readonly IEventPublisher _publisher = publisher;
    private readonly IAppThread _appThread = appThread;
    private readonly DateTime _today = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
    private List<SetListDetail> _sets = [];

    /// <summary>The sets are saved, one after the other, as when Claude has made them.</summary>
    public void Announce()
    {
        _sets = [Mixed("Harbour Friday"), Repeated("Warm Up", 12, JoinState.Ready), Repeated("Peak Hour", 16, JoinState.Unplanned)];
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

    public void Handle(in SaveSetList command)
    {
        var save = command;
        _appThread.Post(() => Save(save));
    }

    public void Handle(in StartSetList command) => Play(SetPlayStage.Planned, SetPlayReason.None, null, null);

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
        var bars = stage switch { SetPlayStage.Planned => 96, SetPlayStage.Armed => 6, SetPlayStage.Running => 9, _ => 0 };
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
            Song("Pressure Systems", "Delta Fold", 9, false, 124.0, 342),
            Song("Low Tide", "Lumen Society", 9, false, 124.5, 365),
            Song("Glass Harbour", "Oblique Strategy", 4, false, 125.0, 351),
            Song("Night Ferry", "Aurelia Vance", 4, false, 126.0, 380),
            Song("Paper Satellites", "Faultline Radio", 11, false, 126.0, 336),
            Song("Copper Wire", "Iris Kade", 11, false, 127.0, 371),
            Song("Signal Lost", "Kessa", 1, true, 136.0, 328),
            Song("Afterimage", "Tarn", 6, false, 128.0, 404) with { State = SongProfileState.NeedsAnalysis },
        ];
        (JoinState State, int Bars, JoinStyle Style)[] joins =
        [
            (JoinState.Ready, 16, JoinStyle.Blend), (JoinState.Ready, 16, JoinStyle.Blend), (JoinState.Ready, 16, JoinStyle.Blend),
            (JoinState.Ready, 8, JoinStyle.Cut), (JoinState.Ready, 16, JoinStyle.Blend), (JoinState.TempoTooFar, 16, JoinStyle.Blend),
            (JoinState.NeedsAnalysis, 0, JoinStyle.Blend),
        ];
        return Set(name, songs, joins, 2530);
    }

    private SetListDetail Repeated(string name, int count, JoinState state)
    {
        var songs = Enumerable.Range(1, count).Select(i => Song($"Demo Song {i}", "Demo Artist", i % 12, i % 2 == 0, 120 + i * 0.5, 300 + i * 7));
        var bars = state == JoinState.Ready ? 16 : 0;
        return Set(name, [.. songs], [.. Enumerable.Repeat((state, bars, JoinStyle.Blend), count - 1)], count * 300);
    }

    private SetListDetail Set(string name, SongProfile[] songs, (JoinState State, int Bars, JoinStyle Style)[] joins, double seconds)
    {
        var ids = songs.Select(_ => Guid.NewGuid()).ToArray();
        var places = songs.Select((song, i) => new SetSong(ids[i], song, i == joins.Length
            ? null
            : new SetJoin(ids[i], ids[i + 1], joins[i].State) { FromBar = 152, ToBar = 16, LengthBars = joins[i].Bars, Style = joins[i].Style })).ToArray();
        return new SetListDetail(Guid.NewGuid(), name, 1, _today, places, seconds, 0);
    }

    private SongProfile Song(string title, string artist, int pitchClass, bool major, double bpm, double seconds) =>
        new(Guid.NewGuid(), SongProfileState.Ready)
        {
            FilePath = $"/home/demo/Music/{title}.mp3", Title = title, Artist = artist, Bpm = bpm, DurationSec = seconds,
            Key = new KeyRef(pitchClass, major),
        };
}
