using System.Buffers.Binary;
using Sholto.App.Audio.Decoding;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Two detuned tones plus quiet noise from a fixed-seed generator, at -14 dBFS or so (four of them sum to under full scale): not music, but full-band and
/// the same every run.</summary>
public sealed class SyntheticTrackWriter : ISyntheticTrackWriter
{
    private const int ChunkFrames = 48_000;
    private const int FileBufferBytes = 1 << 20;

    private const int RiffHeaderBytes = 36;
    private const int FormatChunkBytes = 16;
    private const short PcmFormat = 1;
    private const short Channels = 2;
    private const short BitsPerSample = 16;
    private const int BytesPerSample = BitsPerSample / 8;
    private const short BytesPerFrame = Channels * BytesPerSample;

    private const double BaseToneHz = 110;
    private const int ToneStepHz = 37;
    private const int ToneRangeHz = 400;
    private const double SecondToneRatio = 1.505;
    private const double FirstToneLevel = 0.12;
    private const double SecondToneLevel = 0.08;
    private const double NoiseLevel = 0.03;
    private const double NoiseCentre = 0.5;
    private const double RightLevel = 0.9;

    /// <inheritdoc/>
    public void Write(string path, double seconds, int seed) => WriteSum(path, seconds, [seed]);

    /// <inheritdoc/>
    public void WriteSum(string path, double seconds, IReadOnlyList<int> seeds)
    {
        int rate = AudioFileDecoder.TargetSampleRate;
        long frames = (long)(seconds * rate);
        long dataBytes = frames * BytesPerFrame;
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, FileBufferBytes);
        using (var bw = new BinaryWriter(fs, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            bw.Write("RIFF"u8); bw.Write((int)(RiffHeaderBytes + dataBytes)); bw.Write("WAVE"u8);
            bw.Write("fmt "u8); bw.Write(FormatChunkBytes); bw.Write(PcmFormat); bw.Write(Channels);
            bw.Write(rate); bw.Write(rate * BytesPerFrame); bw.Write(BytesPerFrame); bw.Write(BitsPerSample);
            bw.Write("data"u8); bw.Write((int)dataBytes);
        }

        var parts = seeds.Select(seed => (Seed: seed, Random: new Random(seed))).ToArray();
        var left = new int[ChunkFrames];
        var right = new int[ChunkFrames];
        var chunk = new byte[ChunkFrames * BytesPerFrame];
        for (long start = 0; start < frames; start += ChunkFrames)
        {
            int n = (int)Math.Min(ChunkFrames, frames - start);
            Array.Clear(left);
            Array.Clear(right);
            foreach (var part in parts) Add(part.Seed, part.Random, start, n, rate, left, right);
            for (int i = 0; i < n; i++)
            {
                BinaryPrimitives.WriteInt16LittleEndian(chunk.AsSpan(i * BytesPerFrame), (short)left[i]);
                BinaryPrimitives.WriteInt16LittleEndian(chunk.AsSpan(i * BytesPerFrame + BytesPerSample), (short)right[i]);
            }
            fs.Write(chunk, 0, n * BytesPerFrame);
        }
    }

    // Rounded per part, so a sum of parts is exactly the sum of their files.
    private void Add(int seed, Random random, long start, int n, int rate, int[] left, int[] right)
    {
        double f1 = BaseToneHz + seed * ToneStepHz % ToneRangeHz, f2 = f1 * SecondToneRatio;
        for (int i = 0; i < n; i++)
        {
            double t = (double)(start + i) / rate;
            double s = FirstToneLevel * Math.Sin(2 * Math.PI * f1 * t) + SecondToneLevel * Math.Sin(2 * Math.PI * f2 * t)
                + NoiseLevel * (random.NextDouble() - NoiseCentre);
            left[i] += (int)Math.Round(s * short.MaxValue);
            right[i] += (int)Math.Round(-s * short.MaxValue * RightLevel);
        }
    }
}
