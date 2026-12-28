using Sholto.App.Audio;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.PipeWire;
using Sholto.App.Audio.Playback;

namespace Sholto.App;

/// <summary>Creates the <see cref="ILiveAudioEngine"/> over the two decks. Called at first
/// start and again when the engine has to be rebuilt after an output-device change.</summary>
public interface IAudioEngineFactory
{
    ILiveAudioEngine Create(IEnumerable<INeedsAudioEngine> engineDependents, IPipeWireRouter pipeWireRouter,
        IControllerSoundCard controllerCard, params IDeckPlayback[] decks);
}
