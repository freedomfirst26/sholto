using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Channels;

public interface IPlaybackEngineFactory
{
    SfEngine Create();
}
