using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Health;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.SetLists;
using Sholto.Data.Stems;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.TestSupport.Allocation;

namespace Sholto.Interface.Mcp.Tests.Snapshot;

/// <summary>The snapshot follows a real bus.</summary>
public sealed class AppSnapshotTests : IDisposable
{
    private readonly RecordingFailureSink _failures = new();
    private readonly DataBus _bus;
    private readonly AppSnapshot _snapshot;

    public AppSnapshotTests()
    {
        _bus = new DataBus(_failures);
        _snapshot = new AppSnapshot(_bus, phraseTransitions: false);
    }

    public void Dispose()
    {
        _snapshot.Dispose();
        Assert.Empty(_failures.Failures);
    }

    [Fact]
    public void State_published_before_Start_is_replayed()
    {
        _bus.Publish(new CrossfaderChanged(0.25));
        _bus.Publish(new DeckPlayStateChanged(1, PlayPhase.Playing, false));

        _snapshot.Start();

        Assert.Equal(0.25, _snapshot.Mix.Crossfader.Position);
        Assert.True(_snapshot.Deck(1).IsPlaying);
        Assert.False(_snapshot.Deck(0).IsPlaying);
    }

    [Fact]
    public void Stem_events_land_in_their_slot()
    {
        _snapshot.Start();

        _bus.Publish(new StemMuteChanged(1, 2, true));
        _bus.Publish(new StemLevelChanged(0, 1, 0.4));

        Assert.True(_snapshot.Deck(1).StemMuted[2]);
        Assert.Equal([false, false, false], _snapshot.Deck(0).StemMuted);
        Assert.Equal([1, 0.4, 1], _snapshot.Deck(0).StemLevel);
    }

    [Fact]
    public void Eq_filter_and_trim_land_on_their_deck_and_an_earlier_event_is_replayed()
    {
        var before = new DeckChannelChanged(1, 0, 0.5, 0.5, 0.8, 0.4);
        _bus.Publish(before);

        _snapshot.Start();

        Assert.Equal(before, _snapshot.Deck(1).Channel);
        Assert.Null(_snapshot.Deck(0).Channel);

        _bus.Publish(before with { Low = 0.3 });
        Assert.Equal(0.3, _snapshot.Deck(1).Channel?.Low);
    }

    [Fact]
    public void Events_for_a_deck_or_stem_that_does_not_exist_are_ignored()
    {
        _snapshot.Start();

        _bus.Publish(new DeckPlayStateChanged(2, PlayPhase.Playing, false));
        _bus.Publish(new DeckPlayStateChanged(-1, PlayPhase.Playing, false));
        _bus.Publish(new StemMuteChanged(0, 3, true));

        Assert.False(_snapshot.Deck(0).IsPlaying);
        Assert.False(_snapshot.Deck(1).IsPlaying);
        Assert.Empty(_failures.Failures);
    }

    [Fact]
    public void A_failed_load_is_remembered_on_its_deck()
    {
        _snapshot.Start();
        var failed = new TrackLoadFailed(1, "/m/a.flac", "A");

        _bus.Publish(failed);

        Assert.Equal(failed, _snapshot.Deck(1).LastLoadFailure);
        Assert.Null(_snapshot.Deck(0).LastLoadFailure);
    }

    [Fact]
    public void An_accepted_load_is_remembered_on_its_deck()
    {
        _snapshot.Start();
        var accepted = new LoadAccepted(0, "/m/a.flac", "A", "X");

        _bus.Publish(accepted);

        Assert.Equal(accepted, _snapshot.Deck(0).LastLoadAccepted);
        Assert.Null(_snapshot.Deck(1).LastLoadAccepted);
    }

    [Fact]
    public void A_track_already_on_the_deck_is_kept_for_its_deck()
    {
        _snapshot.Start();
        var already = new TrackAlreadyOnDeck(0, "/m/a.flac");

        _bus.Publish(already);

        Assert.Equal(already, _snapshot.Deck(0).LastAlreadyOnDeck);
        Assert.Null(_snapshot.Deck(1).LastAlreadyOnDeck);
    }

    [Fact]
    public void Memory_points_land_on_their_deck_and_go_when_the_track_does()
    {
        _snapshot.Start();
        var point = new MemoryPoint(7, 12.5, null, CueColour.Red, null, false);

        _bus.Publish(new DeckMemoryChanged(1, [point]));
        Assert.Equal([point], _snapshot.Deck(1).MemoryPoints);
        Assert.Empty(_snapshot.Deck(0).MemoryPoints);

        _bus.Publish(new DeckMemoryChanged(1, []));
        Assert.Empty(_snapshot.Deck(1).MemoryPoints);
    }

    [Fact]
    public void Startup_settled_sets_ready()
    {
        _snapshot.Start();
        Assert.False(_snapshot.Mix.StartupSettled);

        _bus.Publish(new StartupSettled());

        Assert.True(_snapshot.Mix.StartupSettled);
    }

    [Fact]
    public void The_playing_set_is_remembered()
    {
        _snapshot.Start();
        Assert.Equal(SetPlayStage.Off, _snapshot.SetPlay.Stage);
        var playing = new SetPlayChanged(Guid.NewGuid(), SetPlayStage.Armed, SetPlayReason.None, Guid.NewGuid(), 0, Guid.NewGuid(), 1, 12);

        _bus.Publish(playing);

        Assert.Equal(playing, _snapshot.SetPlay);
    }

    [Fact]
    public void After_Dispose_events_no_longer_land()
    {
        _snapshot.Start();
        _bus.Publish(new CrossfaderChanged(0.25));

        _snapshot.Dispose();
        _bus.Publish(new CrossfaderChanged(0.75));

        Assert.Equal(0.25, _snapshot.Mix.Crossfader.Position);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PhraseTransitionsOn_comes_from_the_constructor(bool on)
    {
        using var snapshot = new AppSnapshot(_bus, on);

        Assert.Equal(on, snapshot.Mix.PhraseTransitionsOn);
    }

    [Fact]
    public void A_deck_frame_allocates_nothing()
    {
        var handler = (IEventHandler<DeckFrame>)_snapshot;
        var frame = new DeckFrame(0, 0.5, 60, 1, false, false, -1);
        handler.Handle(in frame);

        var result = new AllocationWindows(1000).Measure(() => handler.Handle(in frame));

        Assert.Equal(0, result.AllocatingWindows);
        Assert.Equal(60, _snapshot.Deck(0).Frame.PlaybackSeconds);
    }
}
