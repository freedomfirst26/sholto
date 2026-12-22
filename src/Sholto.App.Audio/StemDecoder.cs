using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio;

/// <summary>
/// Decodes the four separated stem files into <see cref="StemSamples"/>, in parallel.
/// Implements the <see cref="IStemDecoder"/> port, which lives in <c>Sholto.App.Analysis</c>
/// because that project may not reference this one. With a pool the stems are decoded into
/// reused buffers (the deck playing them hands them back when it lets them go), so switching
/// to stems no longer allocates four track-sized arrays per load.
/// </summary>
public sealed class StemDecoder(IAudioFileDecoder decoder, IBackgroundWork? background = null, IBufferPool<float>? pool = null)
    : IStemDecoder
{
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IBackgroundWork _background = background ?? new PoolBackgroundWork();
    private readonly IBufferPool<float>? _pool = pool;

    /// <inheritdoc/>
    public async Task<StemSamples> DecodeAsync(StemPaths paths, CancellationToken ct = default)
    {
        // Single-track Decode is ~1-3 s on a 4-minute MP3, so doing them serially
        // was a ~5x multiplier on stem load. Task.Run lets the thread pool fan them
        // out across cores; WhenAll joins back when the slowest finishes.
        var dT = _background.RunAsync(() => Decode(paths.Drums));
        var vT = _background.RunAsync(() => Decode(paths.Vocals));
        var bT = _background.RunAsync(() => Decode(paths.Bass));
        var oT = _background.RunAsync(() => Decode(paths.Other));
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
        return new StemSamples(dT.Result, vT.Result, bT.Result, oT.Result);
    }

    private PooledBuffer<float> Decode(string path) =>
        _pool is null ? new PooledBuffer<float>(_decoder.Decode(path)) : _decoder.DecodeInto(path, _pool).Samples;
}
