using System.Buffers.Binary;
using Sholto.App.Audio;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Two detuned tones plus quiet noise from a fixed-seed generator, at -12 dBFS or so: not music, but full-band and
/// the same every run.</summary>
public sealed class SyntheticTrackWriter : ISyntheticTrackWriter
{
    private const int ChunkFrames = 48_000;

    /// <inheritdoc/>
    public void Write(string path, double seconds, int seed)
    {
        int rate = AudioFileDecoder.TargetSampleRate;
        long frames = (long)(seconds * rate);
        long dataBytes = frames * 4;
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20);
        using (var bw = new BinaryWriter(fs, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            bw.Write("RIFF"u8); bw.Write((int)(36 + dataBytes)); bw.Write("WAVE"u8);
            bw.Write("fmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)2);
            bw.Write(rate); bw.Write(rate * 4); bw.Write((short)4); bw.Write((short)16);
            bw.Write("data"u8); bw.Write((int)dataBytes);
        }

        var random = new Random(seed);
        double f1 = 110 + seed * 37 % 400, f2 = f1 * 1.505;
        var chunk = new byte[ChunkFrames * 4];
        for (long start = 0; start < frames; start += ChunkFrames)
        {
            int n = (int)Math.Min(ChunkFrames, frames - start);
            for (int i = 0; i < n; i++)
            {
                double t = (double)(start + i) / rate;
                double s = 0.15 * Math.Sin(2 * Math.PI * f1 * t) + 0.1 * Math.Sin(2 * Math.PI * f2 * t) + 0.03 * (random.NextDouble() - 0.5);
                short left = (short)Math.Round(s * 32767.0);
                short right = (short)Math.Round(-s * 32767.0 * 0.9);
                BinaryPrimitives.WriteInt16LittleEndian(chunk.AsSpan(i * 4), left);
                BinaryPrimitives.WriteInt16LittleEndian(chunk.AsSpan(i * 4 + 2), right);
            }
            fs.Write(chunk, 0, n * 4);
        }
    }
}
