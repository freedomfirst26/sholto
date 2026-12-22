using Avalonia.Media;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>See <see cref="IMinimapCueBrushes"/>.</summary>
internal sealed class MinimapCueBrushes : IMinimapCueBrushes
{
    private const double InactiveLoopAlpha = 0.5;

    private SolidColorBrush[] _full = [];
    private SolidColorBrush[] _dim = [];

    public bool HasColours => _full.Length > 0;

    public void Retone(WaveformPalette palette)
    {
        if (_full.Length != palette.Cues.Count)
        {
            _full = new SolidColorBrush[palette.Cues.Count];
            _dim = new SolidColorBrush[palette.Cues.Count];
            for (int i = 0; i < palette.Cues.Count; i++) { _full[i] = new SolidColorBrush(); _dim[i] = new SolidColorBrush(); }
        }
        for (int i = 0; i < palette.Cues.Count; i++)
        {
            _full[i].Color = palette.Cues[i].WithOpacity(1);
            _dim[i].Color = palette.Cues[i].WithOpacity(InactiveLoopAlpha);
        }
    }

    public IBrush For(CueColour colour, bool dim)
    {
        var brushes = dim ? _dim : _full;
        return brushes[Math.Clamp((int)colour, 0, brushes.Length - 1)];
    }
}
