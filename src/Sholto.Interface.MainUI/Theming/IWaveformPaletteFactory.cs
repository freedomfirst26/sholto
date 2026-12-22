using Avalonia.Media;
using Sholto.Data.Mixer;

namespace Sholto.Interface.MainUI.Theming;

/// <summary>Fills a <see cref="WaveformPalette"/> from a theme's core colours.</summary>
public interface IWaveformPaletteFactory
{
    WaveformPalette FromTheme(WaveformPreset preset, Color bgDeep, Color accent,
        Color mint, Color textBright, Color textMuted, Color transition);

    /// <summary>The theme JSON key (under "cues") of a cue colour, e.g. <c>"red"</c>.</summary>
    string CueKey(CueColour colour);
}
