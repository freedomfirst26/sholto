namespace Sholto.Interface.Bench.Tests.Headless;

/// <summary>Writes a 16-bit stereo 48 kHz WAV: a sine burst of <c>burstSeconds</c>, then silence to <c>totalSeconds</c>.
/// The silence after the burst is where an effect's tail (a reverb, an echo) shows up.</summary>
public sealed class ToneBurstFixture(double frequencyHz, double burstSeconds, double totalSeconds)
{
    private const int SampleRate = ToneFixture.SampleRate;

    private readonly double _frequencyHz = frequencyHz;
    private readonly double _burstSeconds = burstSeconds;
    private readonly double _totalSeconds = totalSeconds;

    public void WriteWav(string path)
    {
        int n = (int)(SampleRate * _totalSeconds);
        int burst = (int)(SampleRate * _burstSeconds);
        using var bw = new BinaryWriter(File.Create(path));
        int dataBytes = n * 4;
        bw.Write("RIFF"u8); bw.Write(36 + dataBytes); bw.Write("WAVE"u8);
        bw.Write("fmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)2);
        bw.Write(SampleRate); bw.Write(SampleRate * 4); bw.Write((short)4); bw.Write((short)16);
        bw.Write("data"u8); bw.Write(dataBytes);
        for (int i = 0; i < n; i++)
        {
            short v = i < burst ? (short)Math.Round(0.5 * Math.Sin(2 * Math.PI * _frequencyHz * i / SampleRate) * 32767.0) : (short)0;
            bw.Write(v); bw.Write(v);
        }
    }
}
