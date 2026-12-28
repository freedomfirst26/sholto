using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Playback;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Decks;

/// <summary>
/// Play/pause/seek, extracted out of <see cref="Deck"/>. The sound itself is behind
/// <see cref="IDeckPlayback"/>.
///
/// <see cref="SeekRelative"/> and <see cref="SeekToFraction"/> compute their
/// target from the provider's true cursor (<paramref
/// name="positionFrames">the position accessor</paramref>), not
/// <c>SoundPlayer.Time</c> — see <see cref="Deck.PositionFrames"/> for why
/// (varispeed/scratch drift the player's own clock away from the real
/// position). <see cref="Deck.PositionFrames"/> stays on Deck, so it's
/// handed in as an accessor rather than recomputed here.
/// </summary>
internal sealed class TransportControl(IDeckPlayback playback, Func<long> positionFrames, ILog log) : ITransportControl
{
    private readonly IDeckPlayback _playback = playback;
    private readonly Func<long> _positionFrames = positionFrames;
    private readonly ILog _log = log;

    /// <inheritdoc/>
    public void Play() => _playback.Play();

    /// <inheritdoc/>
    public void Pause() => _playback.Pause();

    /// <inheritdoc/>
    public void TogglePlay()
    {
        if (!_playback.IsLoaded) { _log.Info("TogglePlay but no track loaded"); return; }
        if (_playback.IsPlaying) _playback.Pause(); else _playback.Play();
    }

    /// <inheritdoc/>
    public void SeekRelative(double seconds)
    {
        if (!_playback.IsLoaded) return;
        double current = _positionFrames() / (double)AudioFileDecoder.TargetSampleRate;
        double target = Math.Clamp(current + seconds, 0.0, _playback.DurationSeconds);
        _playback.Seek(TimeSpan.FromSeconds(target));
    }

    /// <inheritdoc/>
    public void SeekToFraction(double fraction)
    {
        if (!_playback.IsLoaded) return;
        double target = Math.Clamp(fraction, 0.0, 1.0) * _playback.DurationSeconds;
        _playback.Seek(TimeSpan.FromSeconds(target));
    }
}
