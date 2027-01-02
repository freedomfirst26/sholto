using System.Numerics;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Stems;

/// <summary>
/// Decodes the four separated stem files into <see cref="StemSamples"/>, in parallel.
/// Implements the <see cref="IStemDecoder"/> port, which lives in <c>Sholto.App.Analysis</c>
/// because that project may not reference this one. The stems are decoded into
/// reused buffers (the deck playing them hands them back when it lets them go), so switching
/// to stems does not allocate four track-sized arrays per load. Every reader of stem files goes through here, so that each stem is
/// brought back to the level the model produced it at (the files are 16-bit; see <see cref="StemSetManifest"/>).
/// </summary>
public sealed class StemDecoder(IAudioFileDecoder decoder, IBackgroundWork background, IBufferPool<float> pool, IStemManifestFile manifests)
    : IStemDecoder
{
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IBackgroundWork _background = background;
    private readonly IBufferPool<float> _pool = pool;
    private readonly IStemManifestFile _manifests = manifests;

    /// <inheritdoc/>
    public async Task<StemSamples> DecodeAsync(StemPaths paths, CancellationToken ct = default, Action<double>? progress = null)
    {
        // None for a set from before stems had one: its files are played as they are and never subtracted from the track.
        var manifest = _manifests.Read(paths);
        var gate = new object();
        var fractions = new double[4];
        int lastPercent = -1;

        void Report(int stem, double fraction)
        {
            if (progress is null) return;
            lock (gate)
            {
                fractions[stem] = Math.Clamp(fraction, 0, 1);
                double total = 0;
                foreach (double f in fractions) total += f;
                int percent = (int)(total / 4 * 100) / 5 * 5;
                if (percent <= lastPercent) return;
                lastPercent = percent;
                progress(total / 4);
            }
        }

        long Expected(string path)
        {
            if (manifest is not null)
            {
                long frames = (long)Math.Round(manifest.SampleCount * (double)AudioFileDecoder.TargetSampleRate / manifest.SampleRate);
                return frames * AudioFileDecoder.TargetChannels;
            }
            long bytes;
            try { bytes = new FileInfo(path).Length; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return 0; }
            return bytes <= 44 ? 0 : (bytes - 44) / 4 * AudioFileDecoder.TargetSampleRate / 44100 * AudioFileDecoder.TargetChannels;
        }

        PooledBuffer<float> Decode(int stem, string path, long expected)
        {
            var samples = _decoder.DecodeInto(path, _pool, written =>
            {
                if (expected > 0) Report(stem, (double)written / expected);
            }).Samples;
            if (manifest is not null) Scale(samples.Span, manifest.DivisorOf(path));
            return samples;
        }

        // Single-track Decode is ~1-3 s on a 4-minute MP3, so doing them serially
        // was a ~5x multiplier on stem load. Task.Run lets the thread pool fan them
        // out across cores; WhenAll joins back when the slowest finishes.
        var dT = _background.RunAsync(() => Decode(0, paths.Drums, Expected(paths.Drums)));
        var vT = _background.RunAsync(() => Decode(1, paths.Vocals, Expected(paths.Vocals)));
        var bT = _background.RunAsync(() => Decode(2, paths.Bass, Expected(paths.Bass)));
        var oT = _background.RunAsync(() => Decode(3, paths.Other, Expected(paths.Other)));
        try
        {
            await Task.WhenAll(dT, vT, bT, oT);
        }
        catch
        {
            // One stem failed: hand back the ones that decoded.
            foreach (var t in new[] { dT, vT, bT, oT })
                if (t.IsCompletedSuccessfully) t.Result.Release();
            throw;
        }
        if (progress is not null && lastPercent < 100) progress(1.0);
        return new StemSamples(dT.Result, vT.Result, bT.Result, oT.Result) { AtTrueLevel = manifest is not null };
    }

    private void Scale(Span<float> samples, float factor)
    {
        if (factor == 1f) return; // a stem that fitted 16 bits was not divided
        int width = Vector<float>.Count;
        int i = 0;
        for (; i <= samples.Length - width; i += width)
            (new Vector<float>(samples.Slice(i, width)) * factor).CopyTo(samples.Slice(i, width));
        for (; i < samples.Length; i++) samples[i] *= factor;
    }
}
