using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Scratching;

public sealed class DeckScratchFactory : IDeckScratchFactory
{
    public IDeckScratchControl Create(
        IDeckPlayback playback,
        Func<float> playbackSpeed,
        Func<long> positionFrames,
        Action<bool> loopWrapSuspended,
        Func<bool> keyLock) =>
        new DeckScratch(playback, playbackSpeed, positionFrames, loopWrapSuspended, keyLock);
}
