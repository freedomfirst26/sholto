using Avalonia.Media;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>How a hot-cue pad's label is drawn on a cue colour: the theme's dark or light colour, whichever has the
/// higher WCAG contrast against the pad; and when neither reaches <see cref="MinContrast"/>, the light text on a dark chip.</summary>
public sealed class CueLabelPicker
{
    /// <summary>The WCAG AA contrast ratio for normal text.</summary>
    public const double MinContrast = 4.5;

    /// <summary>The label colour on <paramref name="pad"/>, and whether it needs a dark chip behind it.</summary>
    public (Color Text, bool NeedsChip) Pick(Color pad, Color dark, Color light)
    {
        var onDark = Contrast(pad, dark);
        var onLight = Contrast(pad, light);
        var best = onDark >= onLight ? (Color: dark, Ratio: onDark) : (Color: light, Ratio: onLight);
        return best.Ratio >= MinContrast ? (best.Color, false) : (light, true);
    }

    /// <summary>The WCAG contrast ratio (1 to 21) between two colours.</summary>
    public double Contrast(Color a, Color b)
    {
        var (hi, lo) = (Luminance(a), Luminance(b));
        if (lo > hi) (hi, lo) = (lo, hi);
        return (hi + 0.05) / (lo + 0.05);
    }

    /// <summary>The WCAG relative luminance (0 to 1).</summary>
    public double Luminance(Color c)
    {
        double Lin(byte v) { var s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }
}
