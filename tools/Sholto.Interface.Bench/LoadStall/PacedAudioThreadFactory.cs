using SoundFlow.Abstracts;

namespace Sholto.Interface.Bench.LoadStall;

public sealed class PacedAudioThreadFactory : IPacedAudioThreadFactory
{
    public IPacedAudioThread Create(SoundComponent router, int channels, int framesPerCallback, int sampleRate) =>
        new PacedAudioThread(router, channels, framesPerCallback, sampleRate);
}
