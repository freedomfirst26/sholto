using Sholto.Interface.Bench.Scripts;

namespace Sholto.Interface.Bench.Tests.Scripts;

/// <summary>The script format's <c>wav</c> source, whose bits the Rust command line tool has to match.</summary>
public sealed class ScriptWavReaderTests : IDisposable
{
    private readonly ScriptWavReader _reader = new();
    private readonly string _path = Path.Combine(Path.GetTempPath(), "sholto-script-wav-" + Guid.NewGuid().ToString("N") + ".wav");

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void ASample_IsTheIntegerOver32768()
    {
        Write(2, 48000, [0, 1, short.MinValue, short.MaxValue]);

        Assert.Equal([0u, 0x38000000u, 0xBF800000u, 0x3F7FFE00u], _reader.Read(_path).Select(BitConverter.SingleToUInt32Bits));
    }

    [Theory]
    [InlineData(1, 48000, 2)]
    [InlineData(2, 44100, 2)]
    [InlineData(2, 48000, 1)]
    [InlineData(2, 48000, 0)]
    public void AnotherShape_IsRefused(int channels, int rate, int count)
    {
        Write((ushort)channels, (uint)rate, new short[count]);

        Assert.Throws<InvalidDataException>(() => _reader.Read(_path));
    }

    [Fact]
    public void AMissingFile_IsAnError()
    {
        Assert.Throws<FileNotFoundException>(() => _reader.Read(_path));
    }

    /// <summary>A WAV file with an odd-length chunk before the data, to be stepped over.</summary>
    private void Write(ushort channels, uint rate, short[] samples)
    {
        using var writer = new BinaryWriter(File.Create(_path));
        writer.Write("RIFF"u8);
        writer.Write(0u);
        writer.Write("WAVEfmt "u8);
        writer.Write(16u);
        writer.Write((ushort)1);
        writer.Write(channels);
        writer.Write(rate);
        writer.Write(rate * channels * 2);
        writer.Write((ushort)(channels * 2));
        writer.Write((ushort)16);
        writer.Write("LIST"u8);
        writer.Write(3u);
        writer.Write("abc\0"u8);
        writer.Write("data"u8);
        writer.Write((uint)samples.Length * 2);
        foreach (short sample in samples) writer.Write(sample);
    }
}
