namespace Sholto.App.Decks;

/// <summary>The auto gain for a track's measured loudness.</summary>
public interface IAutoGainLevel
{
    /// <summary>The gain, in dB, that brings a track of <paramref name="loudnessLufs"/> to the target, within the boost
    /// and cut limits. NaN or infinite reads as 0 dB (nothing known, nothing applied).</summary>
    double GainDbFor(double loudnessLufs);
}
