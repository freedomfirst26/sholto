namespace Sholto.App.Audio.Scratching;

/// <summary>Vinyl-style scratch control: platter velocity drives playback rate.</summary>
public interface IDeckScratch
{
    bool CanScratch { get; }
    void ScratchRate(double rate);

    /// <summary>Let go: the deck goes back to what it was doing when the scratch began.</summary>
    void EndScratch();

    /// <summary>Let go, and say what the deck does next: play on, or stand still where it was left.</summary>
    void EndScratch(bool keepPlaying);
}
