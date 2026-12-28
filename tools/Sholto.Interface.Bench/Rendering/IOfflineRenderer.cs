using SoundFlow.Structs;
using Sholto.App.Audio.Decks;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.Scenario;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>Renders decks to a WAV file with no audio device involved.</summary>
public interface IOfflineRenderer
{
    void Render(IReadOnlyList<Deck> decks, IBenchEngine engine, AudioFormat deviceFormat, TimeSpan duration, string outWavPath);

    void RenderScenario(BenchScenario scenario, AudioFormat deviceFormat, string outWavPath);

    /// <summary>Pulls exactly <paramref name="frameCount"/> frames from
    /// <paramref name="output"/> into <paramref name="writer"/>.</summary>
    void RenderFrames(IBenchOutput output, WavWriter writer, long frameCount, int channels);
}
