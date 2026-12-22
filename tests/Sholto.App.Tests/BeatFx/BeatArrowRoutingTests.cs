using Sholto.App.BeatFx;
using Sholto.App.Audio.BeatFx;
using Sholto.App.Decks;
using Sholto.App.Mixer;
using Sholto.App.Performance;
using Sholto.App.Tests.Library;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;
using Sholto.Data.PadEffects;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.BeatFx;

/// <summary>The BEAT ◀ ▶ arrows steer whatever was touched last: the pad FX or the Beat FX section (plan D10).</summary>
public class BeatArrowRoutingTests
{
    private static readonly Origin TestOrigin = new(InterfaceIds.Bench, "test", "beat.arrow");

    private readonly BeatFxRig _rig = new();
    private readonly BeatFxCommandHandlers _arrows;
    private readonly BeatFxUnitCommandHandlers _unit;
    private readonly PadCommandHandlers _pads;

    public BeatArrowRoutingTests()
    {
        var lengths = new BeatFxLengths(_rig.Decks, _rig.Bus, _rig.Focus);
        _arrows = new BeatFxCommandHandlers(lengths, _rig.Unit, _rig.Focus);
        _unit = new BeatFxUnitCommandHandlers(_rig.Unit);
        _pads = new PadCommandHandlers(_rig.Decks, new CueRouting(_rig.Decks, new RecordingMasterCueOutput(), _rig.Bus),
            new RecordingDeckHotCues(), new BeatJumpSize(Microsoft.Extensions.Options.Options.Create(new BeatJumpOptions())), lengths);
    }

    private List<(string Effect, int Param, double Value)> PadEchoBeats =>
        _rig.Deck1.Writes.Where(w => w.Effect == "echo" && w.Param == 1).ToList();

    [Fact]
    public void With_nothing_touched_the_arrows_step_the_pad_echo()
    {
        _pads.Handle(new HoldEcho(0, true, TestOrigin));
        _pads.Handle(new HoldEcho(0, false, TestOrigin));

        _arrows.Handle(new ChangeBeatFxLength(0, +1, TestOrigin));

        Assert.Equal([("echo", 1, 1.0)], PadEchoBeats);
        Assert.Empty(_rig.Changes.Received);
    }

    [Fact]
    public void After_FX_SELECT_the_arrows_step_the_unit()
    {
        _unit.Handle(new StepBeatFxSelect(+1, TestOrigin)); // reverb, 4 beats

        _arrows.Handle(new ChangeBeatFxLength(-1, +1, TestOrigin));

        Assert.Equal(8.0, _rig.Changes.Received[^1].Beats);
        Assert.Equal(8.0, _rig.Deck1[BeatFxParamIds.EffectId, BeatFxParamIds.BeatsBase + 1]);
        Assert.Empty(PadEchoBeats);
    }

    [Fact]
    public void After_an_echo_pad_press_the_arrows_are_back_on_the_pad()
    {
        _unit.Handle(new StepBeatFxSelect(+1, TestOrigin));
        _pads.Handle(new HoldEcho(0, true, TestOrigin));
        _pads.Handle(new HoldEcho(0, false, TestOrigin));
        var published = _rig.Changes.Received.Count;

        _arrows.Handle(new ChangeBeatFxLength(0, -1, TestOrigin));

        Assert.Equal([("echo", 1, 0.25)], PadEchoBeats);
        Assert.Equal(published, _rig.Changes.Received.Count);
    }

    [Fact]
    public void Every_unit_command_reaches_the_unit()
    {
        _unit.Handle(new ToggleBeatFx(TestOrigin));
        _unit.Handle(new SetBeatFxLevel(0.7, TestOrigin));
        _unit.Handle(new NudgeBeatFxLevel(+1, TestOrigin));
        _unit.Handle(new SetBeatFxChannel(BeatFxChannel.Deck1, TestOrigin));
        _unit.Handle(new CycleBeatFxChannel(TestOrigin));
        _unit.Handle(new StepBeatFxSelect(+3, TestOrigin));

        var last = _rig.Changes.Received[^1];
        Assert.Equal(6, _rig.Changes.Received.Count);
        Assert.Equal(("filter", 3, 8.0, true, BeatFxChannel.Deck2), (last.EffectId, last.Index, last.Beats, last.On, last.Channel));
        Assert.Equal(0.8, last.Level, 9);
    }
}
