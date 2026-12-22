using SoundFlow.Enums;
using SoundFlow.Structs;
using Xunit;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;

namespace Sholto.App.Audio.Tests.GainStaging;

/// <summary>The COLOR filter's drive and CRUSH's bit grid are referenced to the old pan stage: fed the deck at today's unity
/// level x, they give exactly what they gave when the deck reached them at r·x, scaled back by 1/r. So they sound the same.</summary>
public class EffectDriveReferenceTests
{
    private const float Reference = 0.70710678f;
    private static readonly AudioFormat Format = new() { SampleRate = 48000, Channels = 2, Format = SampleFormat.F32 };

    private float[] Hot(int frames)
    {
        var buffer = new float[frames * 2];
        for (int f = 0; f < frames; f++)
            buffer[f * 2] = buffer[f * 2 + 1] = 0.9f * MathF.Sin(2 * MathF.PI * 180 * f / 48000) + 0.3f * MathF.Sin(2 * MathF.PI * 2500 * f / 48000);
        return buffer;
    }

    private void AssertSameSound(DeckEffect old, DeckEffect now)
    {
        var x = Hot(9600);
        var oldIn = x.Select(s => s * Reference).ToArray();
        for (int start = 0; start < 9600; start += 480)
        {
            old.Process(oldIn.AsSpan(start * 2, 960), 2);
            now.Process(x.AsSpan(start * 2, 960), 2);
        }
        double worst = 0, peak = 0;
        for (int i = 0; i < x.Length; i++)
        {
            worst = Math.Max(worst, Math.Abs(x[i] * Reference - oldIn[i]));
            peak = Math.Max(peak, Math.Abs(oldIn[i]));
        }
        Assert.True(20 * Math.Log10(worst / peak) < -100, $"difference {20 * Math.Log10(worst / peak):0.0} dB below the signal");
    }

    [Fact]
    public void The_filter_sounds_as_it_did_at_the_old_level()
    {
        var old = new DjFilter(null!, Format, new EffectOutputStage(Format), inputReference: 1f);
        var now = new DjFilter(null!, Format, new EffectOutputStage(Format), Reference);
        old.SetPosition(0.15f); now.SetPosition(0.15f); // resonant low-pass, deep into the drive
        AssertSameSound(old, now);
    }

    [Fact]
    public void Crush_sounds_as_it_did_at_the_old_level()
    {
        var old = new CrushEffect(null!, Format, new EffectOutputStage(Format), inputReference: 1f);
        var now = new CrushEffect(null!, Format, new EffectOutputStage(Format), Reference);
        old.SetEnabled(true); now.SetEnabled(true);
        AssertSameSound(old, now);
    }
}
