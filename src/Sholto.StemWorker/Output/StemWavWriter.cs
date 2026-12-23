using System.Buffers.Binary;
using System.Text.Json;
using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Output;

/// <summary>Writes each stem as a 16-bit WAV at 44.1 kHz, interleaved. A stem louder than full scale does not fit 16 bits, so, like
/// demucs's <c>save_audio</c> ("rescale"), it is divided by <c>max(1.01 * its peak, 1)</c>; unlike demucs, the divisor is kept, in the
/// manifest beside the files. The float is scaled by 32767 and truncated toward zero.</summary>
public sealed class StemWavWriter(StemWorkerOptions options) : IStemWavWriter
{
    // The layout this writer produces. The app (StemManifestFile) reads this version only.
    private const int FormatVersion = 1;
    private const string PartialSuffix = ".part";

    private readonly StemWorkerOptions _options = options;
    private readonly string[] _names = HtdemucsShape.SourceOrder.Split(',');
    private readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    public IReadOnlyList<string> Write(SeparatedStems stems, string directory, string fileNameTemplate)
    {
        Directory.CreateDirectory(directory);
        var paths = _names.Select(name => Path.Combine(directory, fileNameTemplate.Replace("{stem}", name).Replace("{ext}", "wav"))).ToList();
        var manifest = Path.Combine(directory, _options.StemSetManifestFileName);
        try
        {
            var divisors = new Dictionary<string, float>();
            for (int s = 0; s < HtdemucsShape.Sources; s++)
                divisors[_names[s]] = WriteStem(paths[s] + PartialSuffix, stems.Channels[s * 2], stems.Channels[s * 2 + 1], stems.Length);
            File.WriteAllText(manifest + PartialSuffix, JsonSerializer.Serialize(new StemSetManifest(
                FormatVersion, _options.ModelDir, _options.DecoderName, HtdemucsShape.SampleRate, stems.Length, divisors), _json));
        }
        catch
        {
            // A full disk, say: leave the older set as it was, and nothing half-written beside it.
            foreach (var path in paths) File.Delete(path + PartialSuffix);
            File.Delete(manifest + PartialSuffix);
            throw;
        }

        // Every new file is complete. The manifest goes first and comes back last, so a set caught halfway through the renames
        // has none and is not trusted.
        File.Delete(manifest);
        foreach (var path in paths) File.Move(path + PartialSuffix, path, overwrite: true);
        File.Move(manifest + PartialSuffix, manifest);
        return paths;
    }

    /// <summary>Writes one stem and returns what its samples were divided by.</summary>
    private float WriteStem(string path, float[] left, float[] right, int length)
    {
        float peak = 0;
        for (int i = 0; i < length; i++) peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
        float divisor = Math.Max(1.01f * peak, 1f);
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

    private short Quantise(float value, float divisor) => (short)(Math.Clamp(value / divisor, -1f, 1f) * 32767f);
}
