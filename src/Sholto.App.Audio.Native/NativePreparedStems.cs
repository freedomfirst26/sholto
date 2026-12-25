using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Native;

/// <summary>The settings for stems not yet on the deck. The engine mixes stems itself, so there is nothing heavy to
/// build and nothing is lent until <see cref="IDeckPlayback.SwitchToStems"/>.</summary>
internal sealed class NativePreparedStems : IPreparedStems
{
    private readonly float[] _gains = [1f, 1f, 1f, 1f];

    public float Speed { get; private set; } = 1f;
    public bool KeyLock { get; private set; }
    public ReadOnlySpan<float> Gains => _gains;

    public void SetSpeed(float speed)
    {
        if (!float.IsNaN(speed)) Speed = speed;
    }

    public void SetKeyLock(bool on) => KeyLock = on;

    public void SetGain(int stem, float gain)
    {
        if (stem >= 0 && stem < _gains.Length) _gains[stem] = gain;
    }

    public void Dispose()
    {
    }
}
