using Avalonia.Media;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>A theme colour at another opacity.</summary>
public static class ColorOpacityExtensions
{
    /// <summary>The colour with its alpha replaced by <paramref name="opacity"/> (0 to 1).</summary>
    public static Color WithOpacity(this Color colour, double opacity) =>
        Color.FromArgb((byte)Math.Round(opacity * 255), colour.R, colour.G, colour.B);
}
