using Avalonia.Media.Imaging;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>The still pictures of the open set's songs: each song's overview is asked for once, and its picture is drawn
/// once per look (size, theme, waveform style, analysis), off the UI thread. A row scrolled out and back finds its
/// picture here. UI thread only.</summary>
public interface ISongOverviewCache
{
    /// <summary>The newest picture of the song with this track id is ready.</summary>
    event Action<Guid>? PictureReady;

    /// <summary>The song's picture. When it is not made yet this starts it and returns the last one, of another look, or
    /// null; <see cref="PictureReady"/> follows.</summary>
    WriteableBitmap? Picture(SetSongStripLook look);

    /// <summary>Forgets every other song.</summary>
    void KeepOnly(IEnumerable<Guid> trackIds);
}
