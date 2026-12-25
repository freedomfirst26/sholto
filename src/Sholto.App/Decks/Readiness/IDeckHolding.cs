using Sholto.App.Library;
using Sholto.Data.Loading;

namespace Sholto.App.Decks.Readiness;

/// <summary>What one deck holds, and the only moves there are between the states of <see cref="DeckContents"/>. App thread.</summary>
public interface IDeckHolding
{
    DeckContents Contents { get; }

    /// <summary>The track whose title the deck shows: the one on its way during a load.</summary>
    Track? Track { get; }

    /// <summary><see cref="Contents"/> as the interfaces see it.</summary>
    DeckLoadState LoadState { get; }

    /// <summary>A load begins. <paramref name="bpmMultiplier"/> is the correction of the track on the deck now, kept in case it comes back.</summary>
    void Begin(Track incoming, bool overOld, double bpmMultiplier);

    /// <summary>The track is in the player.</summary>
    void Land(Track track);

    /// <summary>The load failed and the old track is still in the player: the deck is its again. Returns its BPM correction.</summary>
    double GiveBack();

    /// <summary>The load failed and nothing was there before.</summary>
    void Fail();

    /// <summary>The track was taken off.</summary>
    void Clear();
}
