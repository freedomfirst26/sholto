using Sholto.App.Audio.BeatFx;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Tests.Signals;
using Sholto.Data.Effects;
using Sholto.TestSupport.Decks;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Audio.Tests.Effects;

/// <summary>
/// Bit-exact pins for every effect a DJ switches on and off (and TRIM), over the control moves of one use: tempo, on, a
/// new length, a new tempo, off, on again, Mix, a reset, each in its own block size. The output is hashed
/// (<see cref="Fnv"/>), so any change to an effect's DSP, its timing maths or how its controls reach the audio side
/// changes its row. <see cref="DeckEffectOutputPinTests"/> pins the Mix blend and the reset fade themselves.
/// </summary>
public class SwitchedEffectOutputPinTests
{
    private const int Seed = 20261223;
    private const double FirstBpm = 125.0;
    private const double SecondBpm = 140.0;

    private readonly TestSignals _s = new();

    // Captured on glibc 2.39 before the effects' shared control code was written. Never re-capture to make a refactor pass.
    [LinuxOnlyTheory("The pins depend on the platform maths library (glibc 2.39 libm).")]
    [InlineData(DeckEffectIds.Echo, 0xE60A900424025B8CUL)]
    [InlineData(DeckEffectIds.Roll, 0x7938D61E661F338CUL)]
    [InlineData(DeckEffectIds.Crush, 0xA64C64759BCAF395UL)]
    [InlineData(DeckEffectIds.Trans, 0x1C8763A8F4C78936UL)]
    [InlineData(DeckEffectIds.Reverb, 0x5A59084BE5599802UL)]
    [InlineData(DeckEffectIds.Flanger, 0x3BE232947DEF3EF6UL)]
    [InlineData(DeckEffectIds.FilterSweep, 0xB1E428128C11A989UL)]
    [InlineData(DeckEffectIds.Trim, 0x6AA7A74419E20C6BUL)]
    [InlineData(DeckEffectIds.BeatFxRack, 0x90BFD4AA8480C114UL)]
    public void Output_through_a_press_a_retime_a_release_and_a_reset_is_pinned(string id, ulong expected)
    {
        var effect = new DeckEffectFactoryBuilder().Build().DeckChain
            .Select(f => (DeckEffect)f(null!, _s.Format)).Single(e => e.EffectId == id);
        var hash = new Fnv();
        int part = 0;

        void Run(double seconds, int block)
        {
            var output = _s.Run([effect], _s.NoiseFrames(_s.Frames(seconds), Seed + part++, 0.3f), block);
            foreach (float sample in output) hash.Add(sample);
        }

        // The rack plays every effect it holds in turn, so each phase also covers the crossfade between them.
        void RunSelections(double seconds, int block)
        {
            Run(seconds, block);
            if (effect is not BeatFxRack rack) return;
            for (int i = 1; i <= rack.Members.Count; i++)
            {
                rack.SetParam(BeatFxParamIds.Select, i % rack.Members.Count);
                Run(seconds, block);
            }
        }

        SetTempo(effect, FirstBpm);
        Switch(effect, on: true);
        RunSelections(1.0, 480);

        ChangeAmount(effect);
        SetTempo(effect, SecondBpm);
        RunSelections(0.5, 1024);

        Switch(effect, on: false);
        Run(0.5, 1024);

        Switch(effect, on: true);
        Run(0.2, 64);

        effect.SetParam(DeckEffect.MixParamId, 0.4);
        Run(0.1, 64);

        effect.RequestReset();
        Run(0.2, 64);

        Assert.True(expected == hash.Value, $"{id}: actual 0x{hash.Value:X16}");
    }

    private void SetTempo(DeckEffect effect, double bpm)
    {
        if (effect is ITempoSyncedEffect synced) synced.SetTempo(bpm);
    }

    /// <summary>TRIM has no switch: "on" is the knob up, "off" is the knob at its centre (unity).</summary>
    private void Switch(DeckEffect effect, bool on)
    {
        if (effect.EffectId == DeckEffectIds.Trim) effect.SetParam(TrimEffect.PositionParamId, on ? 0.8 : TrimEffect.DefaultPosition);
        else effect.SetParam(0, on ? 1 : 0);
    }

    /// <summary>The effect's own amount: a new length in beats, the crush knob, or the TRIM position.</summary>
    private void ChangeAmount(DeckEffect effect)
    {
        switch (effect.EffectId)
        {
            case DeckEffectIds.Echo: effect.SetParam(1, 0.25); break;
            case DeckEffectIds.Roll: effect.SetParam(1, 0.125); break;
            case DeckEffectIds.Crush: effect.SetParam(1, 0.9); break;
            case DeckEffectIds.Trans: effect.SetParam(1, 0.125); break;
            case DeckEffectIds.Reverb: effect.SetParam(1, 2); break;
            case DeckEffectIds.Flanger: effect.SetParam(1, 1); break;
            case DeckEffectIds.FilterSweep: effect.SetParam(1, 1); break;
            case DeckEffectIds.Trim: effect.SetParam(TrimEffect.PositionParamId, 0.2); break;
            case DeckEffectIds.BeatFxRack:
                double[] beats = [0.25, 2, 1, 1];
                for (int i = 0; i < beats.Length; i++) effect.SetParam(BeatFxParamIds.BeatsBase + i, beats[i]);
                break;
            default: Assert.Fail($"unknown effect {effect.EffectId}"); break;
        }
    }
}
