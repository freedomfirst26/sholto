using Sholto.App.Audio.Effects;
using Sholto.App.Audio.BeatFx;
using SoundFlow.Abstracts;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.BeatFx;

/// <summary>The per-deck <c>beatfx</c> rack: bit-identical when never used, beat-synced while on, tails on off, no click on
/// an effect change, and on through a track load.</summary>
public sealed class BeatFxRackTests
{
    private readonly TestSignals _s = new();

    private List<SoundModifier> DeckChain() =>
        new DeckEffectFactoryBuilder().Build().DeckChain.Select(f => f(null!, _s.Format)).ToList();

    private BeatFxRack NewRack() => DeckChain().OfType<BeatFxRack>().Single();

    private int IndexOf(string id) =>
        new BeatFxCatalog().Entries.Select((e, i) => (e, i)).Single(p => p.e.Id == id).i;

    [Fact]
    public void A_rack_never_switched_on_leaves_the_deck_bit_identical()
    {
        var input = _s.Noise(2.0, seed: 7);
        var withRack = DeckChain();
        var withoutRack = DeckChain().Where(m => m is not BeatFxRack).ToList();
        Assert.Equal(withRack.Count - 1, withoutRack.Count);

        // A LEVEL/DEPTH move alone (no ON) must not change the sound either.
        withRack.OfType<BeatFxRack>().Single().SetParam(DeckEffect.MixParamId, 0.5);

        Assert.Equal(_s.Run(withoutRack, input), _s.Run(withRack, input));
    }

    private (BeatFxRack rack, float[] output, int impulseFrame) EchoImpulseAt120()
    {
        var rack = NewRack();
        rack.SetTempo(120);
        rack.SetParam(BeatFxParamIds.BeatsBase + IndexOf("echo"), 0.5);
        rack.SetParam(BeatFxParamIds.Select, IndexOf("echo"));
        rack.SetParam(BeatFxParamIds.Enabled, 1);
        var input = _s.Silence(0.5);
        int impulse = _s.Frames(0.1);
        input[2 * impulse] = input[2 * impulse + 1] = 1f;
        return (rack, _s.Run([rack], input), impulse);
    }

    [Fact]
    public void Echo_at_120_bpm_and_half_a_beat_repeats_an_impulse_12000_frames_later()
    {
        var (_, output, impulse) = EchoImpulseAt120();
        var left = _s.Left(output);
        int peak = impulse + 100;
        for (int i = impulse + 100; i < left.Length; i++)
            if (MathF.Abs(left[i]) > MathF.Abs(left[peak])) peak = i;
        Assert.InRange(peak - impulse, 11999, 12001);
        Assert.True(MathF.Abs(left[peak]) > 0.1f, $"echo repeat {left[peak]}");
    }

    [Fact]
    public void Switching_off_lets_the_echo_ring_out_then_the_rack_goes_bit_transparent()
    {
        var (rack, _, _) = EchoImpulseAt120();
        rack.SetParam(BeatFxParamIds.Enabled, 0);

        var tail = _s.Run([rack], _s.Silence(0.5));
        Assert.True(_s.Energy(tail) > 0, "the echo tail should keep ringing after off");

        _s.Run([rack], _s.Silence(new BeatFxRackOptions().TailSeconds + 1.0 - 0.5));
        var input = _s.Noise(0.5, seed: 3);
        Assert.Equal(input, _s.Run([rack], input));
    }

    [Fact]
    public void Changing_effect_while_on_does_not_click()
    {
        var rack = NewRack();
        rack.SetTempo(120);
        rack.SetParam(BeatFxParamIds.Select, IndexOf("echo"));
        rack.SetParam(BeatFxParamIds.Enabled, 1);
        _s.Run([rack], _s.Sine(0.5, 440));

        rack.SetParam(BeatFxParamIds.Select, IndexOf("flanger"));
        var sine = _s.Sine(0.2, 440, startFrame: _s.Frames(0.5));
        var output = _s.Run([rack], sine);

        Assert.True(_s.MaxStep(output) < 2f * _s.MaxStep(sine), $"step {_s.MaxStep(output)} vs sine {_s.MaxStep(sine)}");
        Assert.Equal(IndexOf("flanger"), rack.Selected);
    }

    [Fact]
    public void A_reset_while_on_leaves_the_unit_on_and_wet()
    {
        var rack = NewRack();
        rack.SetParam(BeatFxParamIds.Select, IndexOf("echo"));
        rack.SetParam(BeatFxParamIds.Enabled, 1);
        _s.Run([rack], _s.Sine(0.5, 440));

        rack.RequestReset();
        var sine = _s.Sine(0.6, 440);
        var output = _s.Run([rack], sine);

        Assert.True(rack.IsEnabled);
        int from = _s.Frames(0.4) * 2;
        Assert.True(_s.MaxDiff(output[from..], sine[from..]) > 0.01f, "the echo should be audible again after the reset");
    }

    [Fact]
    public void Each_beats_row_matches_its_members_own_beats_row()
    {
        var rack = NewRack();
        var catalog = new BeatFxCatalog();
        var rows = rack.Params.ToArray();
        for (int i = 0; i < catalog.Entries.Count; i++)
        {
            var row = Assert.Single(rows, p => p.Id == BeatFxParamIds.BeatsBase + i);
            var own = Assert.Single(rack.Members[i].Params.ToArray(), p => p.Id == 1);
            Assert.Equal(catalog.Entries[i].Id, row.Name);
            Assert.Equal((own.Min, own.Max, own.Default), (row.Min, row.Max, row.Default));
        }
        Assert.Contains(rows, p => p.Id == BeatFxParamIds.Enabled && p.Curve == EffectParamCurve.Boolean);
        Assert.Contains(rows, p => p.Id == BeatFxParamIds.Select && p.Max == catalog.Entries.Count - 1);
        Assert.Contains(rows, p => p.Id == DeckEffect.MixParamId);
    }

    [Fact]
    public void The_selected_member_runs_and_select_clamps_to_the_catalogue()
    {
        var rack = NewRack();
        rack.SetParam(BeatFxParamIds.Select, IndexOf("reverb"));
        rack.SetParam(BeatFxParamIds.Enabled, 1);

        var impulse = _s.Silence(0.3);
        impulse[2 * _s.Frames(0.1)] = 1f;
        var wet = _s.Run([rack], impulse);
        Assert.True(_s.Energy(wet[(2 * _s.Frames(0.15))..]) > 0, "reverb tail expected");

        rack.SetParam(BeatFxParamIds.Select, 99);
        Assert.Equal(rack.Members.Count - 1, rack.Selected);
    }

    [Fact]
    public void ProcessBuffer_allocates_nothing_while_on_or_crossfading()
    {
        var rack = NewRack();
        rack.SetParam(BeatFxParamIds.Enabled, 1);
        var buffer = _s.Sine(513.0 / TestSignals.Rate, 440);
        rack.Process(buffer, 2); // warm up (JIT)
        rack.SetParam(BeatFxParamIds.Select, 1);
        rack.Process(buffer, 2);

        var result = new Sholto.TestSupport.Allocation.AllocationWindows(5).Measure(() =>
        {
            for (int i = 0; i < 4; i++)
            {
                rack.SetParam(BeatFxParamIds.Select, i);
                rack.Process(buffer, 2);
            }
        });
        Assert.True(result.AllocatingWindows <= 1, result.ToString());
    }
}
