using System.Buffers.Binary;
using System.Text.Json;
using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Output;

/// <summary>Writes each stem as a 44.1 kHz 16-bit stereo WAV. A stem that passes full scale (drums of a loud master often do) is
/// divided by <c>1.01 * its peak</c>, demucs's "rescale" clip mode; unlike demucs the divisor is kept, in the
/// <see cref="StemSetManifest"/>, so the reader gets the model's own level back.</summary>
public sealed class StemWavWriter(StemWorkerOptions options) : IStemWavWriter
{
    private const string PartSuffix = ".part";
    private const float Headroom = 1.01f;
    // A 16-bit file's full scale: ffmpeg, and every other reader, divides by it. The headroom keeps the largest sample below it.
    private const float FullScale = 32768f;

    private readonly StemWorkerOptions _options = options;
    private readonly string[] _names = HtdemucsShape.SourceOrder.Split(',');
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public IReadOnlyList<string> Write(SeparatedStems stems, string directory, string fileNameTemplate, string decoder)
    {
        Directory.CreateDirectory(directory);
        var paths = _names.Select(name => Path.Combine(directory, fileNameTemplate.Replace("{stem}", name).Replace("{ext}", "wav"))).ToList();
        var manifestPath = Path.Combine(directory, _options.StemSetManifestFileName);
        try
        {
            var divisors = new Dictionary<string, float>();
            for (int s = 0; s < HtdemucsShape.Sources; s++)
                divisors[_names[s]] = WriteStem(paths[s] + PartSuffix, stems.Channels[s * 2], stems.Channels[s * 2 + 1], stems.Length);
            var manifest = new StemSetManifest(
                StemSetManifest.CurrentVersion, _options.ModelDir, HtdemucsShape.SampleRate, stems.Length, decoder, divisors);
            File.WriteAllText(manifestPath + PartSuffix, JsonSerializer.Serialize(manifest, _json));

            // Everything is on disk: swap it in. The manifest goes first and comes back last, so a run killed in between leaves a
            // set without one, which the app separates again rather than trusts.
            File.Delete(manifestPath);
            foreach (var path in paths) File.Move(path + PartSuffix, path, overwrite: true);
            File.Move(manifestPath + PartSuffix, manifestPath);
        }
        catch
        {
            foreach (var part in paths.Append(manifestPath).Select(path => path + PartSuffix).Where(File.Exists)) File.Delete(part);
            throw;
        }
        return paths;
    }

    /// <summary>Writes one stem and returns what it was divided by.</summary>
    private float WriteStem(string path, float[] left, float[] right, int length)
    {
        float peak = 0;
        for (int i = 0; i < length; i++) peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
        float divisor = Math.Max(Headroom * peak, 1f);
        long dataBytes = (long)length * 4;
        using (var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
        {
            var header = new byte[44];
            "RIFF"u8.CopyTo(header);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4), (int)(36 + dataBytes));
            "WAVEfmt "u8.CopyTo(header.AsSpan(8));
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(16), 16);
            BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(20), 1);
            BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(22), 2);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(24), HtdemucsShape.SampleRate);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(28), HtdemucsShape.SampleRate * 4);
            BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(32), 4);
            BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(34), 16);
            "data"u8.CopyTo(header.AsSpan(36));
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(40), (int)dataBytes);
            file.Write(header);

            var block = new byte[(1 << 14) * 4];
            for (int offset = 0; offset < length; offset += 1 << 14)
            {
                int n = Math.Min(1 << 14, length - offset);
                for (int i = 0; i < n; i++)
                {
                    BinaryPrimitives.WriteInt16LittleEndian(block.AsSpan(i * 4), Quantise(left[offset + i], divisor));
                    BinaryPrimitives.WriteInt16LittleEndian(block.AsSpan(i * 4 + 2), Quantise(right[offset + i], divisor));
                }
                file.Write(block, 0, n * 4);
            }
        }
        return divisor;
    }

    private short Quantise(float value, float divisor) => (short)Math.Clamp(MathF.Round(value / divisor * FullScale), short.MinValue, short.MaxValue);
}
