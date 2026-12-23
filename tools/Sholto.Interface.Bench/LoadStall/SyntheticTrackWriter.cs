using System.Buffers.Binary;
using Sholto.App.Audio.Decoding;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Two detuned tones plus quiet noise from a fixed-seed generator, at -12 dBFS or so: not music, but full-band and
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
    private const double FirstToneLevel = 0.15;
    private const double SecondToneLevel = 0.1;
    private const double NoiseLevel = 0.03;
    private const double NoiseCentre = 0.5;
    private const double RightLevel = 0.9;

    /// <inheritdoc/>
    public void Write(string path, double seconds, params int[] seeds)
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

        var randoms = seeds.Select(seed => new Random(seed)).ToArray();
        var tones = seeds.Select(seed => (double)(BaseToneHz + seed * ToneStepHz % ToneRangeHz)).ToArray();
        var chunk = new byte[ChunkFrames * BytesPerFrame];
        for (long start = 0; start < frames; start += ChunkFrames)
        {
            int n = (int)Math.Min(ChunkFrames, frames - start);
            for (int i = 0; i < n; i++)
            {
                double t = (double)(start + i) / rate;
                double s = 0;
                for (int k = 0; k < tones.Length; k++)
                    s += FirstToneLevel * Math.Sin(2 * Math.PI * tones[k] * t) + SecondToneLevel * Math.Sin(2 * Math.PI * tones[k] * SecondToneRatio * t)
                        + NoiseLevel * (randoms[k].NextDouble() - NoiseCentre);
                s = Math.Clamp(s, -1, 1);
                short left = (short)Math.Round(s * (double)short.MaxValue);
                short right = (short)Math.Round(-s * (double)short.MaxValue * RightLevel);
                BinaryPrimitives.WriteInt16LittleEndian(chunk.AsSpan(i * BytesPerFrame), left);
                BinaryPrimitives.WriteInt16LittleEndian(chunk.AsSpan(i * BytesPerFrame + BytesPerSample), right);
            }
            fs.Write(chunk, 0, n * BytesPerFrame);
        }
    }
}
