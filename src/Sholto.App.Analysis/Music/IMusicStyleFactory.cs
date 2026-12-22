namespace Sholto.App.Analysis.Music;

/// <summary>Reads a track's free-text genre tag as its <see cref="MusicStyle"/>.</summary>
public interface IMusicStyleFactory
{
    /// <summary><see cref="MusicStyle.Dance"/> when <paramref name="genre"/> contains a dance tag (case and
    /// punctuation ignored), <see cref="MusicStyle.Unknown"/> when it has no letters or digits, otherwise
    /// <see cref="MusicStyle.Song"/>.</summary>
    MusicStyle Create(string genre);
}
