namespace Sholto.App.Audio.Playback;

/// <summary>A track's stems made ready to play, not yet on the deck (see <see cref="IDeckPlayback.PrepareStems"/>).</summary>
public interface IPreparedStems : IDisposable
{
    void SetSpeed(float speed);
    void SetKeyLock(bool on);
    void SetGain(int stem, float gain);
}
