namespace Sholto.Data.Decks;

/// <summary>Why a deck could not do what was asked of it.</summary>
public enum DeckNotReadyReason
{
    /// <summary>There is no track on the deck.</summary>
    Empty,
    /// <summary>A track is on its way and has not landed yet.</summary>
    Loading,
    /// <summary>The track that was asked for could not be loaded, and nothing was there before it.</summary>
    LoadFailed,
    /// <summary>The track is there but its stems, which every loop needs, are not.</summary>
    NoStems,
}
