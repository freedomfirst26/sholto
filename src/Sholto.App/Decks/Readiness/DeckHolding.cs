using Sholto.App.Library;
using Sholto.Data.Loading;

namespace Sholto.App.Decks.Readiness;

/// <summary>See <see cref="IDeckHolding"/>.</summary>
public sealed class DeckHolding : IDeckHolding
{
    // The track in the player and its BPM correction, while a load over it is under way.
    private Track? _old;
    private double _oldBpmMultiplier = 1.0;

    public DeckContents Contents { get; private set; }

    public Track? Track { get; private set; }

    public DeckLoadState LoadState => Contents switch
    {
        DeckContents.Empty => DeckLoadState.Idle,
        DeckContents.Loaded => DeckLoadState.Loaded,
        DeckContents.Failed => DeckLoadState.Failed,
        _ => DeckLoadState.Loading,
    };

    public void Begin(Track incoming, bool overOld, double bpmMultiplier)
    {
        // A second load before the first has landed is still over the track that is really in the player.
        if (Contents == DeckContents.Loaded)
        {
            _old = Track;
            _oldBpmMultiplier = bpmMultiplier;
        }
        Track = incoming;
        Contents = overOld && _old is not null ? DeckContents.LoadingOverOld : DeckContents.Loading;
    }

    public void Land(Track track) => Hold(track, DeckContents.Loaded);

    public double GiveBack()
    {
        var multiplier = _oldBpmMultiplier;
        Hold(_old, DeckContents.Loaded);
        return multiplier;
    }

    public void Fail() => Hold(Track, DeckContents.Failed);

    public void Clear() => Hold(null, DeckContents.Empty);

    private void Hold(Track? track, DeckContents contents)
    {
        Track = track;
        Contents = contents;
        _old = null;
        _oldBpmMultiplier = 1.0;
    }
}
