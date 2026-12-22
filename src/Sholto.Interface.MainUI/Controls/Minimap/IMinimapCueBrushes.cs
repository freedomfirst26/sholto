using Avalonia.Media;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>The minimap's cached brush per cue colour, full and dimmed.</summary>
internal interface IMinimapCueBrushes
{
    /// <summary>False until a palette has given the brushes their colours.</summary>
    bool HasColours { get; }

    /// <summary>Retones the brushes in place to the palette's cue colours.</summary>
    void Retone(WaveformPalette palette);

    /// <summary>The brush for a cue colour; <paramref name="dim"/> gives the inactive saved loop's.</summary>
    IBrush For(CueColour colour, bool dim);
}
