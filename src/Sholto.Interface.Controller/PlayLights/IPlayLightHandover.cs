namespace Sholto.Interface.Controller.PlayLights;

/// <summary>Which decks' chases run, so the lights hand over on a transition.</summary>
public interface IPlayLightHandover
{
    void SetPlaying(int deck, bool playing);

    /// <summary>The deck's fader and crossfader gain; unknown until the fader has been moved.</summary>
    void SetGain(int deck, bool known, double gain);

    bool Runs(int deck);
}
