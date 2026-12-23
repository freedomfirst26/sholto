namespace Sholto.Interface.Controller.PlayLights;

/// <summary>The light chase a playing deck runs on LOOP IN, LOOP OUT and BEAT SYNC.</summary>
public sealed class PlayLightChaseOptions
{
    /// <summary>Run the chase. Off: those lights behave as they did without it.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Bars before the next song section in which all three lights flash together; 0 turns the countdown off.</summary>
    public int CountdownBars { get; set; } = 4;

    /// <summary>A BEAT SYNC light that would be lit anyway stays lit and blinks off on its beat, instead of lighting
    /// only on that beat.</summary>
    public bool SyncStaysLit { get; set; } = true;

    /// <summary>A deck whose fader and crossfader gain is below this is out of the main mix. The host sets it to
    /// the vocal clash warning's value.</summary>
    public double AudibleGain { get; set; } = 0.05;
}
