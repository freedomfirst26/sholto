using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.Interface.Bench.Rendering;

namespace Sholto.Interface.Bench.Engines;

/// <summary><see cref="IDeckAdvance"/> for the Rust engine, whose decks only move together: renders the whole engine that
/// holds them and throws the sound away.</summary>
public sealed class NativeDeckAdvance(NativeBenchEngineFactory engines) : IDeckAdvance
{
    private const int FramesPerBuffer = OfflineRenderer.FramesPerBuffer;

    private readonly NativeBenchEngineFactory _engines = engines;

    public void Advance(IEnumerable<Deck> decks, TimeSpan span, int channels = 2)
    {
        var outputs = _engines.OutputsOf([.. decks]);
        var scratch = new float[FramesPerBuffer * channels];
        foreach (var output in outputs)
        {
            long left = (long)(span.TotalSeconds * AudioFileDecoder.TargetSampleRate);
            while (left > 0)
            {
                int frames = (int)Math.Min(FramesPerBuffer, left);
                output.Render(scratch.AsSpan(0, frames * channels), channels);
                left -= frames;
            }
        }
    }
}
