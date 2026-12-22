using Sholto.App.Audio.Tempo;

namespace Sholto.App.Audio.Scratching;

public sealed class DeckScratchFactory : IDeckScratchFactory
{
    public IDeckScratchControl Create(
        Func<IVarispeedProvider?> varispeed,
        Func<SoundFlow.Components.SoundPlayer?> player,
        Func<bool> isPlaying,
        Func<float> playbackSpeed,
        Func<long> positionFrames,
        Action<bool> loopWrapSuspended,
        Func<bool> keyLock) =>
        new DeckScratch(varispeed, player, isPlaying, playbackSpeed, positionFrames, loopWrapSuspended, keyLock);
}
