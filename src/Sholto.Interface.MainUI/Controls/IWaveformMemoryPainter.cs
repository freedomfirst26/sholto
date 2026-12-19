using Sholto.Data;
using Sholto.Interface.MainUI.Theming;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>Draws a deck's memory cues, saved loops, hot cues, the pending loop-in and the running loop's drag
/// handles on the scrolling waveform. Positions map to the screen as x = (seconds - centreSec) * pxPerSec +
/// width / 2, the same mapping as the beatgrid and the vocal lane.</summary>
internal interface IWaveformMemoryPainter
{
    /// <summary>The theme's eight cue colours as Skia colours, index = <see cref="CueColour"/>; the same array
    /// until the palette changes.</summary>
    SKColor[] CueColours(WaveformPalette palette);

    /// <summary>Where each visible mark sits, pure geometry: saved loops first, then memory cues, hot cues and
    /// the pending loop-in, each kind in the order given. Marks wholly off screen are left out. The list is
    /// reused by the next call on the same thread.</summary>
    IReadOnlyList<MemoryMark> Layout(in WaveformMemoryLayer layer, float width, double centreSec, double pxPerSec);

    /// <summary>The colour a mark is drawn in: its cue colour, dimmed for a saved loop that is neither active
    /// nor running.</summary>
    SKColor ColourOf(in MemoryMark mark, SKColor[] cues);

    /// <summary>Draws the layer: saved-loop brackets along the top, memory-cue lines and flags (with names),
    /// hot-cue lines and numbered tabs along the bottom, the pending loop-in, and the running loop's handles.</summary>
    void Draw(SKCanvas canvas, in WaveformMemoryLayer layer, float width, float height, double centreSec, double pxPerSec);
}
