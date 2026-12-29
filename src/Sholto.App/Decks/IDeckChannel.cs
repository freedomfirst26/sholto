using Sholto.Data.Mixer;

namespace Sholto.App.Decks;

/// <summary>A deck's EQ, filter and trim as the DJ set them: passes each on to the audio and publishes
/// <see cref="DeckChannelChanged"/> when one really changes. Only the DJ (or an assistant, for the DJ) sets them; no
/// transition does. Runs on the app thread; allocates nothing.</summary>
public interface IDeckChannel
{
    /// <summary>One EQ band (0 low, 1 mid, 2 high), 0 to 1, 0.5 flat. Any other band does nothing.</summary>
    void SetEq(int band, double value);

    /// <summary>The filter, 0 to 1, 0.5 off.</summary>
    void SetFilter(double position);

    /// <summary>The trim, 0 to 1, 0.5 unity.</summary>
    void SetTrim(double position);

    /// <summary>The audio side was reset for a new track: the EQ and the filter are back at the centre, the trim is kept.</summary>
    void ResetForNewTrack();

    /// <summary>Send every value to the audio again. The audio side drops what it is sent before the audio output has
    /// started, so a knob turned during start-up takes hold here, when a track lands on the deck.</summary>
    void Reapply();

    /// <summary>Publish the current values so a subscriber that joins later is replayed them.</summary>
    void PublishCurrent();
}
