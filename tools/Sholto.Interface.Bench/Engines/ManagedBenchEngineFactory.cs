using Sholto.Interface.Bench.Rendering;
using SoundFlow.Backends.MiniAudio;

namespace Sholto.Interface.Bench.Engines;

/// <summary>A fresh <see cref="MiniAudioEngine"/> per engine. Constructing it does not open any playback device: that only
/// happens if something calls <c>InitializePlaybackDevice</c>, which Bench never does. Rendering needs the engine object, not
/// a device.</summary>
public sealed class ManagedBenchEngineFactory(IBenchDeckFactory deckFactory) : IBenchEngineFactory
{
    private readonly IBenchDeckFactory _deckFactory = deckFactory;

    public IBenchEngine Create() => new ManagedBenchEngine(new MiniAudioEngine(), _deckFactory);
}
