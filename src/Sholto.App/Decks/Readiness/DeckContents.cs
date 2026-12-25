using Sholto.Data.Loading;

namespace Sholto.App.Decks.Readiness;

/// <summary>What a deck holds: the one answer to "is it ready?". Moved only by <see cref="DeckHolding"/>;
/// <see cref="DeckLoadState"/> is what the interfaces are told of it.</summary>
public enum DeckContents
{
    /// <summary>No track.</summary>
    Empty,

    /// <summary>A track is being decoded onto a deck that had none. Nothing to hear.</summary>
    Loading,

    /// <summary>A track is being decoded while the previous one is still in the player, where it may go on playing. Title, cues
    /// and grid are the new track's already; position and sound are the old one's.</summary>
    LoadingOverOld,

    /// <summary>One track, in every respect: the only state in which the deck is ready for things that need its track.</summary>
    Loaded,

    /// <summary>The track could not be decoded and the deck had none before: its title is shown, nothing is in the player.
    /// (Over an old track a failed load gives the deck back to that track instead: <see cref="Loaded"/>.)</summary>
    Failed,
}
