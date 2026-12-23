using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>Draws a queued or running phrase transition over the minimap.</summary>
internal interface IMinimapTransitionPainter
{
    /// <summary>Takes the transition colour from the palette.</summary>
    void Retone(MinimapPalette palette);

    /// <summary>The coming mix: a bracket from the phrase line to the window's end (a tint, both edges, and a bar along
    /// the top and the bottom), or a single 2-DIP line when the window has no length.</summary>
    void Draw(DrawingContext context, double? transitionLineSec, double? transitionEndSec, double trackSecs, double w, double h);
}
