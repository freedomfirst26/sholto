namespace Sholto.App.Mixer;

/// <summary>Where MASTER CUE and the headphones MIX knob take effect: the audio engine's headphone bus.</summary>
public interface IMasterCueOutput
{
    void SetMasterCue(bool on);

    /// <summary>Headphones MIX knob: 0 = only the cue side in the phones, 1 = only the master mix, between = a blend.</summary>
    void SetHeadphoneMix(double position);
}
