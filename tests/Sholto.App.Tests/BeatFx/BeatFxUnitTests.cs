using Sholto.App.Audio.Effects;
using Sholto.App.BeatFx;
using Sholto.App.Audio.BeatFx;
using Sholto.Data.BeatFx;

namespace Sholto.App.Tests.BeatFx;

/// <summary>The Beat FX unit: its one state, what it tells each deck's <c>beatfx</c> rack, and what it publishes.</summary>
public class BeatFxUnitTests
{
    private readonly BeatFxRig _rig = new();

    private BeatFxUnit Unit => _rig.Unit;

    [Fact]
    public void Toggle_with_both_channels_enables_the_rack_on_both_decks()
    {
        Unit.Toggle();

        Assert.Equal(1.0, _rig.Enabled(_rig.Deck1));
        Assert.Equal(1.0, _rig.Enabled(_rig.Deck2));

        Unit.Toggle();

        Assert.Equal(0.0, _rig.Enabled(_rig.Deck1));
        Assert.Equal(0.0, _rig.Enabled(_rig.Deck2));
    }

    [Fact]
    public void Deck1_channel_enables_only_deck_1()
    {
        Unit.SetChannel(BeatFxChannel.Deck1);
        Unit.Toggle();

        Assert.Equal(1.0, _rig.Enabled(_rig.Deck1));
        Assert.Equal(0.0, _rig.Enabled(_rig.Deck2));
    }

    [Fact]
    public void Changing_the_channel_while_on_moves_the_effect()
    {
        Unit.Toggle();
        Unit.SetChannel(BeatFxChannel.Deck2);

        Assert.Equal(0.0, _rig.Enabled(_rig.Deck1));
        Assert.Equal(1.0, _rig.Enabled(_rig.Deck2));

        Unit.CycleChannel(); // Deck2 -> Both
        Assert.Equal(1.0, _rig.Enabled(_rig.Deck1));
        Assert.Equal(1.0, _rig.Enabled(_rig.Deck2));

        Unit.CycleChannel(); // Both -> Deck1
        Assert.Equal(1.0, _rig.Enabled(_rig.Deck1));
        Assert.Equal(0.0, _rig.Enabled(_rig.Deck2));
        Assert.Equal(BeatFxChannel.Deck1, _rig.Changes.Received[^1].Channel);
    }

    [Fact]
    public void Select_wraps_both_ways_and_reaches_both_decks()
    {
        Unit.StepSelect(-1);
        Assert.Equal(3.0, _rig.Deck1[BeatFxParamIds.EffectId, BeatFxParamIds.Select]);
        Assert.Equal(3.0, _rig.Deck2[BeatFxParamIds.EffectId, BeatFxParamIds.Select]);
        Assert.Equal("filter", _rig.Changes.Received[^1].EffectId);

        Unit.StepSelect(+1);
        Assert.Equal(0.0, _rig.Deck1[BeatFxParamIds.EffectId, BeatFxParamIds.Select]);
        Assert.Equal("echo", _rig.Changes.Received[^1].EffectId);

        Unit.StepSelect(+5);
        Assert.Equal(1.0, _rig.Deck2[BeatFxParamIds.EffectId, BeatFxParamIds.Select]);
        Assert.Equal("Reverb", _rig.Changes.Received[^1].EffectName);
    }

    [Fact]
    public void Level_clamps_ignores_nan_and_nudges_by_a_tenth()
    {
        Unit.SetLevel(1.7);
        Assert.Equal(1.0, _rig.Deck1[BeatFxParamIds.EffectId, DeckEffect.MixParamId]);

        Unit.SetLevel(-0.3);
        Assert.Equal(0.0, _rig.Deck2[BeatFxParamIds.EffectId, DeckEffect.MixParamId]);

        Unit.SetLevel(0.4);
        Unit.SetLevel(double.NaN);
        Assert.Equal(0.4, _rig.Changes.Received[^1].Level);

        Unit.NudgeLevel(+1);
        Assert.Equal(0.5, _rig.Changes.Received[^1].Level, 9);
        Unit.NudgeLevel(-2);
        Assert.Equal(0.3, _rig.Changes.Received[^1].Level, 9);
        Assert.Equal(0.3, _rig.Deck1[BeatFxParamIds.EffectId, DeckEffect.MixParamId], 9);

        Unit.NudgeLevel(+20);
        Assert.Equal(1.0, _rig.Changes.Received[^1].Level);
    }

    [Fact]
    public void Beats_double_and_halve_within_range_and_each_effect_keeps_its_own()
    {
        Unit.StepBeats(+1);   // echo 1/2 -> 1
        Unit.StepBeats(+10);  // echo clamps at 4
        Assert.Equal(4.0, _rig.Changes.Received[^1].Beats);
        Assert.Equal(4.0, _rig.Deck1[BeatFxParamIds.EffectId, BeatFxParamIds.BeatsBase + 0]);

        Unit.StepBeats(-10);  // echo clamps at 1/8
        Assert.Equal(0.125, _rig.Changes.Received[^1].Beats);

        Unit.StepSelect(+1);  // reverb, default 4
        Assert.Equal(4.0, _rig.Changes.Received[^1].Beats);
        Unit.StepBeats(-1);
        Assert.Equal(2.0, _rig.Changes.Received[^1].Beats);
        Assert.Equal(2.0, _rig.Deck2[BeatFxParamIds.EffectId, BeatFxParamIds.BeatsBase + 1]);
        Assert.Equal(0.125, _rig.Deck2[BeatFxParamIds.EffectId, BeatFxParamIds.BeatsBase + 0]);

        Unit.StepSelect(-1);  // back to echo, which kept 1/8
        Assert.Equal(0.125, _rig.Changes.Received[^1].Beats);
    }

    [Fact]
    public void Every_row_of_beats_reaches_both_racks()
    {
        Unit.Announce();
        Unit.Toggle();

        var catalog = _rig.Catalog.Entries;
        for (int i = 0; i < catalog.Count; i++)
        {
            Assert.Equal(catalog[i].DefaultBeats, _rig.Deck1[BeatFxParamIds.EffectId, BeatFxParamIds.BeatsBase + i]);
            Assert.Equal(catalog[i].DefaultBeats, _rig.Deck2[BeatFxParamIds.EffectId, BeatFxParamIds.BeatsBase + i]);
        }
    }

    [Fact]
    public void Every_call_publishes_the_whole_state()
    {
        Unit.StepSelect(+2);
        Unit.StepBeats(-1);
        Unit.SetLevel(0.8);
        Unit.SetChannel(BeatFxChannel.Deck2);
        Unit.Toggle();

        Assert.Equal(5, _rig.Changes.Received.Count);
        Assert.Equal(new BeatFxChanged("flanger", "Flanger", 2, 4, 8.0, 0.8, true, BeatFxChannel.Deck2), _rig.Changes.Received[^1]);
    }

    [Fact]
    public void Announce_publishes_the_defaults_without_taking_the_arrows()
    {
        Unit.Announce();

        Assert.Equal(new BeatFxChanged("echo", "Echo", 0, 4, 0.5, 0.5, false, BeatFxChannel.Both), _rig.Changes.Received.Single());
        Assert.False(_rig.Focus.BeatFxHasFocus);
    }

    [Fact]
    public void Touching_the_unit_takes_the_beat_arrows()
    {
        Unit.Toggle();

        Assert.True(_rig.Focus.BeatFxHasFocus);
    }
}
