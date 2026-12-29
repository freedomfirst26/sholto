using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Mixer;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Effects;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.TestSupport.Allocation;

namespace Sholto.App.Tests.Decks;

/// <summary>EQ, filter and trim, from the commands to what both decks announce on one bus.</summary>
public sealed class DeckChannelTests : IDisposable
{
    private const int Rate = 48000;
    private const int High = 2;

    private static readonly Origin Knob = new(InterfaceIds.Bench, "test", "knob");
    private static readonly Track SomeTrack = new("/music/a.mp3", "A", "Artist", TimeSpan.FromMinutes(3));

    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly OfflineEngine _engine = new();
    private readonly ScriptedPorts _ports1;
    private readonly IDeckSession _deck1;
    private readonly IDeckSession _deck2;

    public DeckChannelTests()
    {
        _ports1 = new ScriptedPorts(new TestDeckFactory(_engine).Create());
        _deck1 = new DeckSessionRig(_ports1, bus: _bus).Session;
        _deck2 = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()), index: 1, _bus).Session;
        var handlers = new MixerCommandHandlers(new DeckPair(_deck1, _deck2), new StubMixer());
        _bus.Register<SetEq>(handlers);
        _bus.Register<SetFilter>(handlers);
        _bus.Register<SetTrim>(handlers);
    }

    public void Dispose() => _engine.Dispose();

    private DeckChannelChanged Flat(int deck) => new(deck, 0.5, 0.5, 0.5, 0.5, 0.5);

    /// <summary>What a subscriber that joins now is told.</summary>
    private List<DeckChannelChanged> Replayed()
    {
        var handler = new RecordingHandler<DeckChannelChanged>();
        using var subscription = _bus.Subscribe(handler);
        return handler.Received;
    }

    /// <summary>What is announced from here on.</summary>
    private List<DeckChannelChanged> Watch()
    {
        var handler = new RecordingHandler<DeckChannelChanged>();
        _bus.Subscribe(handler);
        handler.Received.Clear();
        return handler.Received;
    }

    [Fact]
    public void Both_decks_start_at_the_centre_as_they_play()
    {
        Assert.Equal([Flat(0), Flat(1)], Replayed());
    }

    [Fact]
    public void Each_change_is_published_once_with_the_other_values_beside_it()
    {
        var seen = Watch();

        _bus.Send(new SetEq(0, 0, 0.1, Knob));
        _bus.Send(new SetEq(0, 1, 0.2, Knob));
        _bus.Send(new SetEq(0, 2, 0.3, Knob));
        _bus.Send(new SetFilter(0, 0.4, Knob));
        _bus.Send(new SetTrim(0, 0.6, Knob));

        Assert.Equal(
            [
                Flat(0) with { Low = 0.1 },
                Flat(0) with { Low = 0.1, Mid = 0.2 },
                Flat(0) with { Low = 0.1, Mid = 0.2, High = 0.3 },
                Flat(0) with { Low = 0.1, Mid = 0.2, High = 0.3, Filter = 0.4 },
                new DeckChannelChanged(0, 0.1, 0.2, 0.3, 0.4, 0.6),
            ],
            seen);
    }

    [Fact]
    public void Repeating_the_current_value_publishes_nothing()
    {
        SetEverything(0);
        var seen = Watch();

        SetEverything(0);
        _bus.Send(new SetEq(1, High, 0.5, Knob));
        _bus.Send(new SetFilter(1, 0.5, Knob));
        _bus.Send(new SetTrim(1, 0.5, Knob));

        Assert.Empty(seen);
    }

    [Fact]
    public void A_value_past_the_end_of_the_knob_is_the_end()
    {
        var seen = Watch();

        _bus.Send(new SetEq(0, 0, -1, Knob));
        _bus.Send(new SetEq(0, 0, -2, Knob));
        _bus.Send(new SetTrim(0, 3, Knob));

        Assert.Equal([Flat(0) with { Low = 0 }, Flat(0) with { Low = 0, Trim = 1 }], seen);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void A_band_that_does_not_exist_changes_nothing(int band)
    {
        var seen = Watch();

        _bus.Send(new SetEq(0, band, 0.1, Knob));

        Assert.Empty(seen);
    }

    [Fact]
    public void The_decks_are_separate_and_a_late_subscriber_gets_the_current_values_of_both()
    {
        _bus.Send(new SetEq(0, 0, 0, Knob));
        _bus.Send(new SetFilter(1, 0.9, Knob));
        _bus.Send(new SetEq(0, 0, 0.2, Knob));

        Assert.Equal([Flat(0) with { Low = 0.2 }, Flat(1) with { Filter = 0.9 }], Replayed());
    }

    [Fact]
    public void Beginning_a_load_resets_eq_and_filter_in_one_event_and_keeps_the_trim()
    {
        SetEverything(0);
        SetEverything(1);
        var seen = Watch();

        _deck1.BeginLoad(SomeTrack);

        Assert.Equal([Flat(0) with { Trim = 0.6 }], seen);
    }

    [Fact]
    public void Loading_onto_a_deck_at_the_centre_publishes_nothing()
    {
        var seen = Watch();

        _deck1.BeginLoad(SomeTrack);
        _deck1.LoadTrack(SomeTrack, SomeTrack.FilePath, new float[8]);

        Assert.Empty(seen);
    }

    [Fact]
    public void A_knob_turned_while_the_track_loads_stays_turned_when_it_lands()
    {
        _deck1.BeginLoad(SomeTrack);
        _bus.Send(new SetEq(0, 0, 0, Knob));
        var seen = Watch();

        _deck1.LoadTrack(SomeTrack, SomeTrack.FilePath, new float[8]);

        Assert.Empty(seen);
        Assert.Equal(Flat(0) with { Low = 0 }, Replayed()[0]);
    }

    [Fact]
    public void Emptying_a_deck_changes_nothing()
    {
        _deck1.BeginLoad(SomeTrack);
        _deck1.LoadTrack(SomeTrack, SomeTrack.FilePath, new float[8]);
        SetEverything(0);
        var seen = Watch();

        _deck1.Unload();

        Assert.Empty(seen);
    }

    [Fact]
    public void Holding_the_deck_before_its_start_is_not_a_setting_of_the_DJ()
    {
        var seen = Watch();

        _deck1.HeldForStart = true;

        Assert.Empty(seen);
    }

    /// <summary>The audio side drops what it is sent before the output has started. What the deck announced must still be
    /// what the track plays with.</summary>
    [Theory]
    [InlineData(DeckEffectIds.Trim)]
    [InlineData(DeckEffectIds.Eq)]
    [InlineData(DeckEffectIds.ColorFilter)]
    public void Knobs_turned_before_the_audio_started_are_heard_on_the_track_that_loads(string effectId)
    {
        _bus.Send(new SetTrim(0, 0, Knob));
        _deck1.BeginLoad(SomeTrack);
        _bus.Send(new SetEq(0, 0, 0, Knob));
        _bus.Send(new SetFilter(0, 1, Knob));
        _engine.Start();

        // A steady level is all lows: a trim or low band at 0, or a filter fully to the high-pass side, each silences it.
        var steady = new float[Rate * 4];
        Array.Fill(steady, 0.5f);
        _deck1.LoadTrack(SomeTrack, SomeTrack.FilePath, steady);
        // Only the knob under test stays turned, so that it alone has to silence the level.
        var playback = _ports1.Playback;
        if (effectId != DeckEffectIds.Trim) playback.SetEffectParam(DeckEffectIds.Trim, DeckEffectIds.TrimPositionParam, DeckEffectIds.TrimDefaultPosition);
        if (effectId != DeckEffectIds.Eq) playback.SetEffectParam(DeckEffectIds.Eq, 0, 1);
        if (effectId != DeckEffectIds.ColorFilter) playback.SetEffectParam(DeckEffectIds.ColorFilter, 0, 0.5);
        playback.Play();

        var second = _engine.Render(Rate);

        Assert.Equal(0f, second[^1], 0.001f);
    }

    [Fact]
    public void Turning_a_knob_allocates_nothing_after_warm_up()
    {
        var seen = new CountingEventHandler<DeckChannelChanged>();
        _bus.Subscribe(seen);
        Turn();
        var before = seen.Count;

        var result = new AllocationWindows(5).Measure(Turn);

        Assert.Equal(5 * 3 * 100, seen.Count - before);
        Assert.True(result.AllocatingWindows <= 1, result.ToString());

        void Turn()
        {
            for (var i = 0; i < 100; i++)
            {
                var value = i / 100.0;
                _bus.Send(new SetEq(0, 0, value, Knob));
                _bus.Send(new SetFilter(0, value, Knob));
                _bus.Send(new SetTrim(0, value, Knob));
            }
        }
    }

    private void SetEverything(int deck)
    {
        for (var band = 0; band <= High; band++) _bus.Send(new SetEq(deck, band, 0.1, Knob));
        _bus.Send(new SetFilter(deck, 0.8, Knob));
        _bus.Send(new SetTrim(deck, 0.6, Knob));
    }
}
