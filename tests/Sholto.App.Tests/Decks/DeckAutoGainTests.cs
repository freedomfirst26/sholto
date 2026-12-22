using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Tests.Segments;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Decks;

/// <summary>Auto gain levels each deck by its track's measured loudness as the analysis lands, follows the on/off
/// setting, and resets on a new load.</summary>
public class DeckAutoGainTests
{
    private static readonly Origin Origin = new(InterfaceIds.Bench, "test", "auto-gain");
    private static readonly Track Loud = new("/music/loud.mp3", "Loud", "A", TimeSpan.FromMinutes(3));
    private static readonly Track Quiet = new("/music/quiet.mp3", "Quiet", "B", TimeSpan.FromMinutes(3));

    private readonly ScriptedPorts[] _ports;
    private readonly AutoGainParamEffects[] _effects;
    private readonly IDeckSession[] _sessions;
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly RecordingHandler<DeckAutoGainChanged> _deckEvents = new();
    private readonly RecordingHandler<AutoGainChanged> _onOff = new();
    private readonly DeckAutoGain _autoGain;

    public DeckAutoGainTests()
    {
        _effects = new AutoGainParamEffects[2];
        _ports = new ScriptedPorts[2];
        _sessions = new IDeckSession[2];
        for (int deck = 0; deck < 2; deck++)
        {
            var inner = new TestDeckFactory().Create();
            _effects[deck] = new AutoGainParamEffects(inner.Effects);
            _ports[deck] = new ScriptedPorts(inner, effects: _effects[deck]);
            _sessions[deck] = new DeckSessionRig(_ports[deck]).Session;
        }
        var options = Options.Create(new AutoGainOptions());
        _autoGain = new DeckAutoGain(new DeckPair(_sessions[0], _sessions[1]), new AutoGainLevel(options), _bus, options);
        _autoGain.Start();
        _bus.Subscribe(_deckEvents);
        _bus.Subscribe(_onOff);
    }

    private void Load(int deck, Track track, double? lufs)
    {
        _sessions[deck].BeginLoad(track);
        _sessions[deck].LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);
        var analysis = new SyntheticTrackBuilder(120).AddStandardStructure().Build().Analysis with { LoudnessLufs = lufs };
        _ports[deck].Loading.Analysis.Set(analysis);
    }

    private DeckAutoGainChanged Last(int deck) => _deckEvents.Received.Last(e => e.Deck == deck);

    [Fact]
    public void Starts_on_and_announces_it()
    {
        Assert.True(_autoGain.On);
        Assert.True(Assert.Single(_onOff.Received).On);
    }

    [Fact]
    public void Two_tracks_10_dB_apart_are_levelled_to_the_same_target()
    {
        Load(0, Loud, -6.0);
        Load(1, Quiet, -16.0);

        Assert.Equal(-4.0, _effects[0].AutoGainDb!.Value, 6);
        Assert.Equal(6.0, _effects[1].AutoGainDb!.Value, 6);
        Assert.Equal(new DeckAutoGainChanged(0, true, -4.0, -6.0), Last(0));
        Assert.Equal(new DeckAutoGainChanged(1, true, 6.0, -16.0), Last(1));
    }

    [Fact]
    public void Turning_it_off_puts_both_decks_back_to_0_dB_and_on_again_relevels()
    {
        Load(0, Loud, -6.0);

        _autoGain.Handle(new SetAutoGain(false, Origin));
        Assert.Equal(0.0, _effects[0].AutoGainDb);
        Assert.False(Last(0).Applied);
        Assert.Equal(-6.0, Last(0).LoudnessLufs);
        Assert.False(_onOff.Received.Last().On);

        _autoGain.Handle(new SetAutoGain(true, Origin));
        Assert.Equal(-4.0, _effects[0].AutoGainDb!.Value, 6);
    }

    [Fact]
    public void A_new_track_with_no_loudness_yet_does_not_keep_the_previous_tracks_gain()
    {
        Load(0, Loud, -6.0);

        Load(0, Quiet, null);

        Assert.Equal(0.0, _effects[0].AutoGainDb);
        Assert.Equal(new DeckAutoGainChanged(0, false, 0.0, null), Last(0));
    }

    [Fact]
    public void An_unmeasured_track_plays_at_0_dB()
    {
        Load(0, Loud, null);

        Assert.Equal(0.0, _effects[0].AutoGainDb);
        Assert.False(Last(0).Applied);
    }

    [Fact]
    public void A_choice_raises_Chosen_but_a_restore_does_not()
    {
        var chosen = new List<bool>();
        _autoGain.Chosen += chosen.Add;

        _autoGain.Restore(false);
        _autoGain.Handle(new SetAutoGain(true, Origin));
        _autoGain.Handle(new SetAutoGain(true, Origin));   // no change, nothing raised

        Assert.Equal([true], chosen);
    }

    [Fact]
    public void A_repeat_BasicReady_publishes_nothing_new()
    {
        Load(0, Loud, -6.0);
        int before = _deckEvents.Received.Count;

        _ports[0].Loading.Analysis.Set(_ports[0].Loading.Analysis.Basic!);

        Assert.Equal(before, _deckEvents.Received.Count);
    }
}
