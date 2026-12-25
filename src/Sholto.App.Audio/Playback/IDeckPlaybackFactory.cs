namespace Sholto.App.Audio.Playback;

/// <summary>Builds each deck's <see cref="IDeckPlayback"/>.</summary>
public interface IDeckPlaybackFactory
{
    IDeckPlayback Create(int deckIndex);
}
