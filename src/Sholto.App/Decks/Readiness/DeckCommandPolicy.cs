namespace Sholto.App.Decks.Readiness;

/// <summary>What becomes of a deck command while the deck is not ready for it. One for every command that acts on a deck, in
/// <see cref="DeckCommandPolicies"/>.</summary>
public enum DeckCommandPolicy
{
    /// <summary>It belongs to the deck, not to a track (volume, EQ, tempo, Key lock, a held effect, loading itself): it always runs.</summary>
    Always,

    /// <summary>It is a setting for the track (PLAY, a stem's mute or level): taken at once, shown at once, and applied when the
    /// track is there. Refused on a deck with no track on it or on its way.</summary>
    Remember,

    /// <summary>It works on what is heard (the platter): it runs while there is a track in the player that belongs to the title or
    /// is still playing, and does nothing otherwise.</summary>
    WhileHeard,

    /// <summary>It only makes sense on the track that is there (cues, jumps, grid edits): refused until the deck is
    /// <see cref="DeckContents.Loaded"/>.</summary>
    NeedsTrack,

    /// <summary>As <see cref="NeedsTrack"/>, and the track's stems must be there too: every loop is played from them.</summary>
    NeedsStems,
}
