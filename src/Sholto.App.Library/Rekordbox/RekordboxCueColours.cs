using Sholto.Data.Mixer;

namespace Sholto.App.Library.Rekordbox;

/// <inheritdoc cref="IRekordboxCueColours"/>
/// <remarks>Converts to HSV and buckets the hue. The boundaries interpret rekordbox's palette, so they are format
/// facts and stay <c>const</c>.</remarks>
public sealed class RekordboxCueColours : IRekordboxCueColours
{
    private const double MinSaturation = 0.2;
    private const double MinValue = 0.15;

    private const double OrangeFrom = 15;
    private const double YellowFrom = 45;
    private const double GreenFrom = 75;
    private const double AquaFrom = 150;
    private const double BlueFrom = 195;
    private const double PurpleFrom = 255;
    private const double PinkFrom = 290;
    private const double RedFrom = 345;

    public CueColour? Nearest(RekordboxRgb rgb)
    {
        double r = rgb.R / 255.0, g = rgb.G / 255.0, b = rgb.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var chroma = max - min;
        var saturation = max == 0 ? 0 : chroma / max;
        if (saturation < MinSaturation || max < MinValue) return null;

        var hue = Hue(r, g, b, max, chroma);
        return hue switch
        {
            >= RedFrom or < OrangeFrom => CueColour.Red,
            < YellowFrom => CueColour.Orange,
            < GreenFrom => CueColour.Yellow,
            < AquaFrom => CueColour.Green,
            < BlueFrom => CueColour.Aqua,
            < PurpleFrom => CueColour.Blue,
            < PinkFrom => CueColour.Purple,
            _ => CueColour.Pink,
        };
    }

    private double Hue(double r, double g, double b, double max, double chroma)
    {
        double sector;
        if (max == r) sector = (g - b) / chroma;
        else if (max == g) sector = 2 + (b - r) / chroma;
        else sector = 4 + (r - g) / chroma;
        var degrees = sector * 60;
        return degrees < 0 ? degrees + 360 : degrees;
    }
}
