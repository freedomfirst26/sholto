using System.Globalization;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>How an effect's length in beats reads on screen.</summary>
public static class BeatLengthExtensions
{
    /// <summary>The bare length: a fraction of a beat as "1/n" (0.0625 → "1/16", 0.5 → "1/2"), whole and longer lengths
    /// as the number ("4", "1.5").</summary>
    public static string ToBeatLabel(this double beats) =>
        beats >= 1.0
            ? beats.ToString("0.##", CultureInfo.InvariantCulture)
            : "1/" + Math.Round(1.0 / beats).ToString("0", CultureInfo.InvariantCulture);

    /// <summary>The length with its unit, as the deck's pad-FX label reads it: "1 beat", "4 beats", or "1/2" for a
    /// fraction.</summary>
    public static string ToBeatPhrase(this double beats) =>
        beats >= 1.0 ? beats.ToBeatLabel() + (beats == 1.0 ? " beat" : " beats") : beats.ToBeatLabel();
}
