using Sholto.App.Audio.Playback;

namespace Sholto.App.Mixer;

/// <summary>Told which audio engine to forward MASTER CUE to, once the engine exists.</summary>
public interface IMasterCueEngineSink
{
    void Attach(ILiveAudioEngine engine);
}
