using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Stems;
using Sholto.StemWorker.Output;
using Sholto.StemWorker.Separation;
using Sholto.TestSupport.Logging;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>The stems' whole way from the worker to the deck, over a temp folder: the worker's own writer, the app's own decoder
/// lineup, stem decoder and balancer. Needs ffmpeg, which every test machine has (it is a required dependency).</summary>
internal sealed class StemRoundTripRig : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("sholto-stem-round-trip-").FullName;

    public RecordingLogFactory Logs { get; } = new();
    public StemPaths Paths => new(_dir);
    public string PathOf(string name) => Path.Combine(_dir, name);

    public void Write(SeparatedStems stems) =>
        new StemWavWriter(new StemWorkerOptions()).Write(stems, Path.Combine(_dir, StemPaths.ModelDir), "{stem}.{ext}");

    public Task<StemSamples> ReadStems() =>
        new StemDecoder(Lineup(), new PoolBackgroundWork(), new BufferPool<float>(Options.Create(new BufferPoolOptions())), new StemManifestFile()).DecodeAsync(Paths);

    public StemSamples Balance(StemSamples stems, float[] mixture) =>
        new CheckedStemMixtureBalancer(new StemMixtureBalancer(), new StemMixtureCheck(Options.Create(new StemMixtureOptions())), Logs.Create("Deck"))
            .Balance(stems, mixture);

    /// <summary>Decodes a file as a deck does: 48 kHz stereo.</summary>
    public float[] DeckDecode(string path) => Lineup().Decode(path);

    /// <summary>44.1 kHz stereo floats resampled to the deck's rate by the deck's own decoder.</summary>
    public float[] AtDeckRate(float[] interleaved, string name = "part.wav")
    {
        Encode(interleaved, 44100, name, "-c:a", "pcm_f32le");
        return DeckDecode(PathOf(name));
    }

    /// <summary>Encodes stereo floats with ffmpeg to <paramref name="name"/> in the rig's folder.</summary>
    public string Encode(float[] interleaved, int sampleRate, string name, params string[] codec)
    {
        var psi = new ProcessStartInfo("ffmpeg") { RedirectStandardInput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var a in (string[])["-v", "error", "-y", "-f", "f32le", "-ar", sampleRate.ToString(), "-ac", "2", "-i", "-", .. codec, PathOf(name)])
            psi.ArgumentList.Add(a);
        using var ffmpeg = Process.Start(psi)!;
        var errors = ffmpeg.StandardError.ReadToEndAsync();
        using (var stdin = ffmpeg.StandardInput.BaseStream) stdin.Write(MemoryMarshal.AsBytes(interleaved.AsSpan()));
        ffmpeg.WaitForExit();
        Assert.True(ffmpeg.ExitCode == 0, errors.GetAwaiter().GetResult());
        return PathOf(name);
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private IAudioFileDecoder Lineup() => new AudioDecoderFactory().Create(
        new FfmpegDecodeStrategy("ffmpeg"), new FlacDecodeStrategy(new SoundFlow.Structs.AudioFormat()), new NAudioDecoding());
}
