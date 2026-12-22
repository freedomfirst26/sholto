namespace Sholto.Interface.MainUI.Configuration;

/// <summary>How the phase meter between the decks is shown, supplied via <c>IOptions&lt;PhaseMeterDisplayOptions&gt;</c>. Defaults live here.</summary>
public sealed class PhaseMeterDisplayOptions
{
    /// <summary>How many full beats the decks' bars must stay out of line (or back in line) before the beat counters
    /// appear (or go), so a flicker at a beat edge does not blink them. Counted on deck 1's beat changes; 0 reacts at once.</summary>
    public int BarsOffHoldBeats { get; set; } = 1;

    /// <summary>The bars count as out of line once the downbeats are at least this many beats apart; half a beat is where the
    /// nearest whole-beat offset stops being zero.</summary>
    public double BarsOffBeats { get; set; } = 0.5;
}
