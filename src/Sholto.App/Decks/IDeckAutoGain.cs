using Sholto.Data.Messaging;
using Sholto.Data.Mixer;

namespace Sholto.App.Decks;

/// <summary>Auto gain for both decks: when on, each deck's TRIM stage is levelled by its track's measured loudness
/// (see <see cref="IAutoGainLevel"/>) as soon as the basic analysis lands; TRIM still turns the deck relative to that.
/// Publishes <see cref="AutoGainChanged"/> and one <see cref="DeckAutoGainChanged"/> per deck. App thread only.</summary>
public interface IDeckAutoGain : ICommandHandler<SetAutoGain>
{
    /// <summary>Whether auto gain is on.</summary>
    bool On { get; }

    /// <summary>The DJ turned auto gain on or off, with the new value; not raised by <see cref="Restore"/>. The lifecycle
    /// remembers it.</summary>
    event Action<bool>? Chosen;

    /// <summary>Subscribe to both decks and announce the current state.</summary>
    void Start();

    /// <summary>The setting from disk: changes the decks, never raises <see cref="Chosen"/>.</summary>
    void Restore(bool on);
}
