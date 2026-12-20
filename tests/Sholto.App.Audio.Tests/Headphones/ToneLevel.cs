namespace Sholto.App.Audio.Tests.Headphones;

/// <summary>Measures one sine's level in one channel of an interleaved buffer (a single DFT bin).</summary>
internal sealed class ToneLevel
{
    /// <summary>Peak amplitude of <paramref name="frequency"/> in <paramref name="channel"/>; pick a frequency that is a whole number of
    /// cycles in the buffer so the bin is exact.</summary>
    public double Amplitude(float[] buffer, int channels, int channel, double frequency, int sampleRate)
    {
        int frames = buffer.Length / channels;
        double re = 0, im = 0, w = 2 * Math.PI * frequency / sampleRate;
        for (int f = 0; f < frames; f++)
        {
            double x = buffer[f * channels + channel];
            re += x * Math.Cos(w * f);
            im -= x * Math.Sin(w * f);
        }
        return 2 * Math.Sqrt(re * re + im * im) / frames;
    }

    /// <summary>Level in dBFS; -inf for exact silence.</summary>
    public double Dbfs(double amplitude) => amplitude <= 0 ? double.NegativeInfinity : 20 * Math.Log10(amplitude);
}
