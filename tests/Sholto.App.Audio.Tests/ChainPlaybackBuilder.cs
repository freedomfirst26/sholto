using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Playback;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests;

/// <summary>A real SoundFlow playback with no engine, for tests that hand it an effect chain
/// (<see cref="SoundFlowDeckPlayback.AttachModifiers"/>).</summary>
internal sealed class ChainPlaybackBuilder
{
    public SoundFlowDeckPlayback Build() =>
        new([], new PlaybackProviderFactoryBuilder().Build(), new AudioFileDecoder([]), new RecordingLogFactory().Create("Deck"));
}
