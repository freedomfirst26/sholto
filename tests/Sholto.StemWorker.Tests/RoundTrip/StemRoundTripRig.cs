using System.Diagnostics;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Stems;
using Sholto.StemWorker.Output;
using Sholto.TestSupport.Decks;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>Writes stems with the worker's own writer and reads them back the way a deck does: ffmpeg, the stem decoder, the
/// balancer and the stem-mix provider. Needs ffmpeg, which the app needs too.</summary>
internal sealed class StemRoundTripRig : IDisposable
{
    public string Folder { get; } = Directory.CreateTempSubdirectory("sholto-stem-roundtrip-").FullName;
    public IAudioFileDecoder Decoder { get; } = new AudioFileDecoder([new FfmpegDecodeStrategy("ffmpeg")]);
    public StemPaths Paths => new(Folder);

    public void Dispose() => Directory.Delete(Folder, recursive: true);

    public IStemWavWriter Writer() => new StemWavWriter(new StemWorkerOptions());

    public void Write(LoudSong song) => Writer().Write(song.Stems, Path.Combine(Folder, StemPaths.ModelDir), "{stem}.{ext}", "test");

    public Task<StemSamples> ReadAsync() => new StemDecoderBuilder().Build(Decoder).DecodeAsync(Paths);

    public IStemMixtureBalancer Balancer() => new StemMixtureBalancerBuilder().Build();

    /// <summary>Interleaved stereo floats through ffmpeg into any container it writes, then decoded as the deck decodes it.</summary>
    public string Encode(float[] interleaved, int rate, string fileName, params string[] codec)
    {
        var raw = Path.Combine(Folder, fileName + ".f32");
        var path = Path.Combine(Folder, fileName);
        File.WriteAllBytes(raw, System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(interleaved).ToArray());
        var psi = new ProcessStartInfo("ffmpeg") { UseShellExecute = false };
        foreach (var a in new[] { "-v", "error", "-y", "-f", "f32le", "-ar", rate.ToString(), "-ac", "2", "-i", raw }.Concat(codec).Append(path))
            psi.ArgumentList.Add(a);
        using var process = Process.Start(psi)!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
        return path;
    }

    /// <summary>What the deck plays with <paramref name="muted"/> down (null: every stem up), up to the shorter of the two.</summary>
    public float[] Play(StemSamples stems, int? muted)
    {
        var provider = new PlaybackProviderFactoryBuilder().Build().CreateStems(stems, AudioFileDecoder.TargetSampleRate);
        if (muted is { } stem) provider.SetGain(stem, 0f);
        var played = new float[stems.Length - 8];
        int filled = 0;
        while (filled < played.Length)
        {
            int read = provider.ReadBytes(played.AsSpan(filled, Math.Min(4096, played.Length - filled)));
            if (read == 0) break;
            filled += read;
        }
        return played;
    }

    public double Energy(ReadOnlySpan<float> a)
    {
        double e = 0;
        foreach (float x in a) e += (double)x * x;
        return e;
    }
}
