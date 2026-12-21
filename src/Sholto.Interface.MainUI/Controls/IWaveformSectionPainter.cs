using Sholto.Interface.MainUI.Theming;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>Draws a thin band of the song's section colours (intro, build, drop, ...) along the top of a deck's scrolling
/// waveform, the same colours the minimap shows, so a coming section is seen on the main waveform too. Positions map to
/// the screen as x = (seconds - centreSec) * pxPerSec + width / 2, the same mapping as the beatgrid.</summary>
internal interface IWaveformSectionPainter
{
    /// <summary>One colour per section kind (index = <see cref="Sholto.Data.DeckSectionKind"/>) taken from the minimap
    /// palette; the same array until the palette changes.</summary>
    SKColor[] KindColours(MinimapPalette palette);

    /// <summary>Draws the band across the visible width, a 1 px gap in the gap colour at each section's start.</summary>
    void Draw(SKCanvas canvas, in WaveformSectionLayer layer, float width, double centreSec, double pxPerSec);
}
