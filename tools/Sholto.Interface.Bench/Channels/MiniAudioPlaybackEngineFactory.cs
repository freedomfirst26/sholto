using SoundFlow.Backends.MiniAudio;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Channels;

public sealed class MiniAudioPlaybackEngineFactory : IPlaybackEngineFactory
{
    public SfEngine Create() => new MiniAudioEngine();
}
