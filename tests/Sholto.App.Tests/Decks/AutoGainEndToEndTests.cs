using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Loudness;
using Sholto.App.Audio.Effects;
using Sholto.App.Decks;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Tests.Decks;

/// <summary>The feature's acceptance criterion, in process: two tracks 10 dB apart in loudness, of different timbre,
/// measured by the analyser, levelled by the default options and played through the deck's real TRIM effect, come out
/// within 1 LU of each other. (Bench's `autogain` subcommand proves the same through a whole deck, measured by
/// ffmpeg.)</summary>
public class AutoGainEndToEndTests
{
    private const int Rate = 48000;
    private static readonly AudioFormat Format = new() { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };

    private readonly LoudnessAnalyzer _meter = new();
    private readonly AutoGainLevel _level = new(Options.Create(new AutoGainOptions()));

    // Noise pulsing at 120 BPM: a bright, loud "master".
    private float[] PulsingNoise(double gain, int seconds)
    {
        var rnd = new Random(7);
        var s = new float[Rate * seconds * 2];
        for (int i = 0; i < Rate * seconds; i++)
        {
            double pulse = 0.3 + 0.7 * Math.Abs(Math.Sin(Math.PI * 2.0 * i / Rate));
            float v = (float)(gain * pulse * (rnd.NextDouble() * 2 - 1));
            s[2 * i] = v;
            s[2 * i + 1] = v;
        }
        return s;
    }

    // A low two-note chord: a dark, quiet one.
    private float[] Chord(double gain, int seconds)
    {
        var s = new float[Rate * seconds * 2];
        for (int i = 0; i < Rate * seconds; i++)
        {
            double t = (double)i / Rate;
            float v = (float)(gain * (Math.Sin(2 * Math.PI * 110 * t) + 0.6 * Math.Sin(2 * Math.PI * 165 * t)));
            s[2 * i] = v;
            s[2 * i + 1] = v;
        }
        return s;
    }

    private float[] ThroughTrim(float[] track, double autoGainDb)
    {
        var trim = (DeckEffect)new DeckEffectFactoryBuilder().Build().DeckChain[0](null!, Format);
        trim.SetParam(TrimEffect.AutoGainParamId, autoGainDb);
        var output = (float[])track.Clone();
        const int block = 1024 * 2;
        for (int at = 0; at < output.Length; at += block)
            trim.Process(output.AsSpan(at, Math.Min(block, output.Length - at)), 2);
        return output;
    }

    [Fact]
    public void Two_tracks_10_dB_apart_play_within_1_dB_with_auto_gain_on()
    {
        var loud = PulsingNoise(0.9, 20);
        var quiet = Chord(0.25, 20);
        double loudLufs = _meter.Measure(loud, 2, Rate)!.Value;
        double quietLufs = _meter.Measure(quiet, 2, Rate)!.Value;
        Assert.InRange(loudLufs - quietLufs, 9.5, 12.0);   // the fixture really is ~10 dB apart

        double loudOut = _meter.Measure(ThroughTrim(loud, _level.GainDbFor(loudLufs)), 2, Rate)!.Value;
        double quietOut = _meter.Measure(ThroughTrim(quiet, _level.GainDbFor(quietLufs)), 2, Rate)!.Value;

        Assert.InRange(Math.Abs(loudOut - quietOut), 0.0, 1.0);
        Assert.Equal(new AutoGainOptions().TargetLufs, loudOut, 0.5);
    }
}
