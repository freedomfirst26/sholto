using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Tests;

/// <summary>Hands every deck the one <see cref="RecordingDeckPlayback"/>.</summary>
internal sealed class RecordingDeckPlaybackFactory(RecordingDeckPlayback playback) : IDeckPlaybackFactory
{
    private readonly RecordingDeckPlayback _playback = playback;

    public IDeckPlayback Create(int deckIndex) => _playback;
}
