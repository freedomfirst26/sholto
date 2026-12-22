using SoundFlow.Abstracts;

namespace Sholto.Interface.Bench.LoadStall;

public interface IPacedAudioThreadFactory
{
    IPacedAudioThread Create(SoundComponent router, int channels, int framesPerCallback, int sampleRate);
}
