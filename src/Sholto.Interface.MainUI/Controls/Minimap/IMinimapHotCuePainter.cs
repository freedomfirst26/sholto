using Avalonia.Media;
using Sholto.Data.Cues;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>Draws the hot cues over the minimap: a full-height line in the cue colour (dark halo beneath), a tab at the
/// bottom holding the pad number, and a label chip (name, else pad number) beside it, moved up a row when it would
/// collide with a neighbour.</summary>
internal interface IMinimapHotCuePainter
{
    /// <summary>Takes the outline, chip and label colours from the palette.</summary>
    void Retone(MinimapPalette palette);

    void Draw(DrawingContext context, HotCue[] cues, double trackSecs, double w, double h);
}
