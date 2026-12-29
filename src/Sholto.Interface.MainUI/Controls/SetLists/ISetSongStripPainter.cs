using Sholto.Data.SetLists;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>Draws a song's still picture: the coloured section line on top, the whole song's waveform below it, on
/// nothing, so the row's own colour shows through. Safe off the UI thread.</summary>
public interface ISetSongStripPainter
{
    /// <summary>Null when there is no room. Without an overview only the section line is drawn.</summary>
    SKImage? Paint(SetSongStripLook look, SongOverview? overview);
}
