using System.Numerics;
using System.Runtime.InteropServices;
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
/// to stems does not allocate four track-sized arrays per load.
/// <para>The one way into a stem file: it undoes what the worker divided each stem by, so everything downstream (playback, vocal
/// peaks and regions, the balancer, the bench) gets the level the model produced. A set without a manifest comes out as it is on
/// disk, marked as not matching the track.</para>
/// </summary>
public sealed class StemDecoder(IAudioFileDecoder decoder, IBackgroundWork background, IBufferPool<float> pool,
    IStemSetManifestReader manifests)
    : IStemDecoder
{
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IBackgroundWork _background = background;
    private readonly IBufferPool<float> _pool = pool;
    private readonly IStemSetManifestReader _manifests = manifests;

    /// <inheritdoc/>
    public async Task<StemSamples> DecodeAsync(StemPaths paths, CancellationToken ct = default)
    {
        var divisors = _manifests.TryRead(paths)?.Divisors;
        // Single-track Decode is ~1-3 s on a 4-minute MP3, so doing them serially
        // was a ~5x multiplier on stem load. Task.Run lets the thread pool fan them
        // out across cores; WhenAll joins back when the slowest finishes.
        var dT = _background.RunAsync(() => Decode(paths.Drums, divisors?.Drums));
        var vT = _background.RunAsync(() => Decode(paths.Vocals, divisors?.Vocals));
        var bT = _background.RunAsync(() => Decode(paths.Bass, divisors?.Bass));
        var oT = _background.RunAsync(() => Decode(paths.Other, divisors?.Other));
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
        return new StemSamples(dT.Result, vT.Result, bT.Result, oT.Result) { MatchTrack = divisors is not null };
    }

    private PooledBuffer<float> Decode(string path, float? divisor)
    {
        var samples = _decoder.DecodeInto(path, _pool).Samples;
        if (divisor is { } d && d != 1f) Multiply(samples.Span, d);
        return samples;
    }

    private void Multiply(Span<float> samples, float gain)
    {
        var whole = MemoryMarshal.Cast<float, Vector<float>>(samples);
        for (int i = 0; i < whole.Length; i++) whole[i] *= gain;
        for (int i = whole.Length * Vector<float>.Count; i < samples.Length; i++) samples[i] *= gain;
    }
}
