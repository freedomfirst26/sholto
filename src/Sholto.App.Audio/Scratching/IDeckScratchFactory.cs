using Sholto.App.Audio.Tempo;

namespace Sholto.App.Audio.Scratching;

public interface IDeckScratchFactory
{
    /// <summary>One deck's scratch component over that deck's live accessors. <paramref name="keyLock"/> is the
    /// deck's Key lock, handed back to the provider when a scratch ends.</summary>
    IDeckScratchControl Create(
        Func<IVarispeedProvider?> varispeed,
        Func<SoundFlow.Components.SoundPlayer?> player,
        Func<bool> isPlaying,
        Func<float> playbackSpeed,
        Func<long> positionFrames,
        Action<bool> loopWrapSuspended,
        Func<bool> keyLock);
}
