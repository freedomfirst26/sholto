namespace Sholto.Interface.Bench.Scripts;

/// <inheritdoc cref="IScriptSignals"/>
/// <remarks>Integer arithmetic and IEEE single-precision basic operations only, in the order the format page writes them:
/// no maths library on a sample and no fused multiply-add.</remarks>
public sealed class ScriptSignals : IScriptSignals
{
    private const int SampleRate = 48000;
    private const uint RightPhaseOffset = 0x20000000;
    private const int ClickFrames = 96;

    public float[] Tones(uint seed, int frames, IReadOnlyList<ScriptPartial> partials, float noise)
    {
        var samples = new float[frames * 2];
        var generator = new ScriptNoise(seed);
        var increments = new uint[partials.Count];
        for (int p = 0; p < partials.Count; p++)
            increments[p] = unchecked((uint)(((ulong)partials[p].Hz << 32) / SampleRate));

        for (int n = 0; n < frames; n++)
        {
            for (int side = 0; side < 2; side++)
            {
                uint offset = side == 0 ? 0u : RightPhaseOffset;
                float acc = 0f;
                for (int p = 0; p < increments.Length; p++)
                {
                    uint phase = unchecked((uint)n * increments[p] + offset);
                    uint ramp = phase >> 8;
                    int t = (int)(ramp < 0x800000 ? ramp : 0x1000000 - ramp);
                    float tri = (float)(t - 0x400000) / 4194304f;
                    float part = tri * partials[p].Amp;
                    acc = acc + part;
                }
                // The generator advances even when the noise level is 0.
                float hiss = generator.Next() * noise;
                samples[n * 2 + side] = acc + hiss;
            }
        }
        return samples;
    }

    public float[] Noise(uint seed, int frames, float amp)
    {
        var samples = new float[frames * 2];
        var generator = new ScriptNoise(seed);
        for (int i = 0; i < samples.Length; i++) samples[i] = generator.Next() * amp;
        return samples;
    }

    public float[] Clicks(double bpm, int frames, float amp)
    {
        var samples = new float[frames * 2];
        long period = (long)Math.Floor(2880000.0 / bpm + 0.5);
        for (int n = 0; n < frames; n++)
        {
            int k = (int)(n % period);
            if (k >= ClickFrames) continue;
            float sign = (k / 24) % 2 == 0 ? 1f : -1f;
            float fade = (float)(ClickFrames - k) / ClickFrames;
            float level = amp * fade;
            float value = level * sign;
            samples[n * 2] = value;
            samples[n * 2 + 1] = value;
        }
        return samples;
    }

    public float[] Silence(int frames) => new float[frames * 2];
}
