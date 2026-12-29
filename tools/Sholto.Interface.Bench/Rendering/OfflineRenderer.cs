using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Dsp;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.Scenario;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>
/// Renders an engine's bus to a WAV file with no audio device involved, as fast as the CPU can mix, not in
/// real time.
/// </summary>
/// <param name="benchDeck">Builds the offline engine and decks a scenario render runs against.</param>
/// <param name="crossfade">The crossfade curve the scenario runner applies.</param>
public sealed class OfflineRenderer(IBenchDeck benchDeck, ICrossfadeCurve crossfade, IAudioFileDecoder decoder) : IOfflineRenderer
{
    /// <summary>Frames rendered per call. Arbitrary: large enough to keep the loop count sane, small enough to bound
    /// the buffer. Shared with the deck advance's own loop.</summary>
    internal const int FramesPerBuffer = 4096;

    public void Render(
        IReadOnlyList<Deck> decks,
        IBenchEngine engine,
        BenchFormat deviceFormat,
        TimeSpan duration,
        string outWavPath)
    {
        var output = engine.Output;
        using var writer = new WavWriter(outWavPath, deviceFormat.SampleRate, deviceFormat.Channels);
        long totalFrames = (long)(duration.TotalSeconds * deviceFormat.SampleRate);
        RenderFrames(output, writer, totalFrames, deviceFormat.Channels);
    }

    /// <summary>Pulls exactly <paramref name="frameCount"/> frames from
    /// <paramref name="output"/> and appends them to <paramref name="writer"/>.
    /// Factored out of <see cref="Render"/> so a scenario's "wait N seconds" step
    /// can render incrementally between other steps (load/gain/crossfader changes
    /// take effect between calls) instead of only ever rendering one fixed span
    /// up front.</summary>
    public void RenderFrames(IBenchOutput output, WavWriter writer, long frameCount, int channels)
    {
        var buffer = new float[FramesPerBuffer * channels];
        long framesWritten = 0;
        while (framesWritten < frameCount)
        {
            int frames = (int)Math.Min(FramesPerBuffer, frameCount - framesWritten);
            var span = buffer.AsSpan(0, frames * channels);
            output.Render(span, channels);
            writer.WriteInterleaved(span);
            framesWritten += frames;
        }
    }

    /// <summary>Runs a scenario end-to-end into a WAV: builds two bare decks on a
    /// fresh offline engine, then lets
    /// <see cref="Sholto.Interface.Bench.Scenario.ScenarioRunner"/> drive load/gain/play/
    /// crossfader/wait against them — "wait" is the only step that actually
    /// produces output (via <see cref="RenderFrames"/>); everything else takes
    /// effect instantly, same as flipping a control between two renders. Both decks
    /// are unloaded before it returns or throws, so no source file is left open.</summary>
    public void RenderScenario(BenchScenario scenario, BenchFormat deviceFormat, string outWavPath)
    {
        using var engine = benchDeck.CreateEngine();
        var deck1 = benchDeck.Create(engine);
        var deck2 = benchDeck.Create(engine);
        try
        {
            var output = engine.Output;
            using var writer = new WavWriter(outWavPath, deviceFormat.SampleRate, deviceFormat.Channels);

            var runner = new Scenario.ScenarioRunner(
                new Dictionary<int, Deck> { [1] = deck1, [2] = deck2 },
                advance: span =>
                {
                    long frames = (long)(span.TotalSeconds * deviceFormat.SampleRate);
                    RenderFrames(output, writer, frames, deviceFormat.Channels);
                },
                crossfade,
                decoder);
            runner.Run(scenario);
        }
        finally
        {
            // The decks are this call's own: unload them so each loaded track's streaming source file is closed.
            try { deck1.Unload(); }
            finally { deck2.Unload(); }
        }
    }
}
