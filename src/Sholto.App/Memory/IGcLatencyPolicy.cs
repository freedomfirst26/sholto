namespace Sholto.App.Memory;

/// <summary>How the garbage collector is allowed to pause the process. While a deck plays, a blocking full
/// collection can freeze the audio callback for longer than its buffer, so the deck stutters; this asks the
/// runtime to avoid those while music is playing and lets it go back to its own choice once it stops.</summary>
public interface IGcLatencyPolicy
{
    /// <summary>Music is playing: avoid blocking full collections (background ones still run).</summary>
    void EnterPlaying();

    /// <summary>Nothing is playing: give the collector back the mode it had before <see cref="EnterPlaying"/>.</summary>
    void LeavePlaying();
}
