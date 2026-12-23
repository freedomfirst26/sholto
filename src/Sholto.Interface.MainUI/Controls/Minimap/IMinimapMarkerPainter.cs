using Avalonia.Media;
using Sholto.Data.Cues;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>Draws the cue point, the memory cues and the saved loops over the minimap.</summary>
internal interface IMinimapMarkerPainter
{
    /// <summary>Takes the cue-point colour from the palette.</summary>
    void Retone(WaveformPalette palette);

    /// <summary>The cue point: a thin full-height line with a down-triangle on the top edge.</summary>
    void DrawCuePoint(DrawingContext context, double cueSec, double trackSecs, double w, double h);

    /// <summary>Each memory cue a down-triangle on the top edge, each saved loop a bar on the bottom edge, dim unless it
    /// is the active loop.</summary>
    void DrawMemoryPoints(DrawingContext context, MemoryPoint[] points, double trackSecs, double w, double h);
}
