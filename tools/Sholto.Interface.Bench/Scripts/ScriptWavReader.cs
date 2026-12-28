using System.Buffers.Binary;

namespace Sholto.Interface.Bench.Scripts;

/// <inheritdoc cref="IScriptWavReader"/>
/// <remarks>16-bit PCM, stereo, 48 kHz only; each sample is the integer divided by 32768, which is exact. Its own parser,
/// matching <c>sources.rs</c> rule for rule, so that no decoding library stands between the two engines.</remarks>
public sealed class ScriptWavReader : IScriptWavReader
{
    private const int SampleRate = 48000;
    private const long MaxFrames = SampleRate * 600L;

    public float[] Read(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.Length < 12 || !bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) || !bytes.AsSpan(8, 4).SequenceEqual("WAVE"u8))
            throw Refused(path, "not a WAV file");

        ReadOnlySpan<byte> format = default, data = default;
        bool hasFormat = false, hasData = false;
        long at = 12;
        while (at + 8 <= bytes.Length && !(hasFormat && hasData))
        {
            var id = bytes.AsSpan((int)at, 4);
            long size = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan((int)at + 4, 4));
            if (at + 8 + size > bytes.Length) throw Refused(path, "a chunk runs past the end of the file");
            var body = bytes.AsSpan((int)at + 8, (int)size);
            if (!hasFormat && id.SequenceEqual("fmt "u8))
            {
                format = body;
                hasFormat = true;
            }
            else if (!hasData && id.SequenceEqual("data"u8))
            {
                data = body;
                hasData = true;
            }
            // A chunk of odd length is followed by one byte of padding.
            at += 8 + size + (size & 1);
        }

        if (!hasFormat) throw Refused(path, "no fmt chunk");
        if (!hasData) throw Refused(path, "no data chunk");
        if (format.Length < 16
            || BinaryPrimitives.ReadUInt16LittleEndian(format) != 1
            || BinaryPrimitives.ReadUInt16LittleEndian(format[2..]) != 2
            || BinaryPrimitives.ReadUInt32LittleEndian(format[4..]) != SampleRate
            || BinaryPrimitives.ReadUInt16LittleEndian(format[14..]) != 16)
            throw Refused(path, "only 16-bit PCM, stereo, 48000 Hz is read");
        if (data.Length == 0 || data.Length % 4 != 0) throw Refused(path, "the data is empty or not whole stereo frames");
        if (data.Length / 4 > MaxFrames) throw Refused(path, "a source is too long");

        var samples = new float[data.Length / 2];
        for (int i = 0; i < samples.Length; i++)
            samples[i] = BinaryPrimitives.ReadInt16LittleEndian(data[(i * 2)..]) / 32768f;
        return samples;
    }

    private InvalidDataException Refused(string path, string why) => new($"{path}: {why}");
}
