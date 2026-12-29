using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Tests;

/// <summary>Stems made ready through a <see cref="SpyDeckPlayback"/>, remembering what they were asked for.</summary>
internal sealed class SpyPreparedStems(IPreparedStems inner) : IPreparedStems
{
    public IPreparedStems Inner { get; } = inner;
    public float RequestedSpeed { get; private set; } = 1f;
    public bool KeyLockRequested { get; private set; }

    public void SetSpeed(float speed)
    {
        RequestedSpeed = speed;
        Inner.SetSpeed(speed);
    }

    public void SetKeyLock(bool on)
    {
        KeyLockRequested = on;
        Inner.SetKeyLock(on);
    }

    public void SetGain(int stem, float gain) => Inner.SetGain(stem, gain);
    public void Dispose() => Inner.Dispose();
}
