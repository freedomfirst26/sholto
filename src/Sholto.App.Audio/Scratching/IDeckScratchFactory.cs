using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Scratching;

public interface IDeckScratchFactory
{
    /// <summary>One deck's scratch component over that deck's playback and live accessors. <paramref name="keyLock"/> is the
    /// deck's Key lock, handed back to the playback when a scratch ends.</summary>
    IDeckScratchControl Create(
        IDeckPlayback playback,
        Func<float> playbackSpeed,
        Func<long> positionFrames,
        Action<bool> loopWrapSuspended,
        Func<bool> keyLock);
}
