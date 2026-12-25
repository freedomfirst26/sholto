using Sholto.App.Decks.Readiness;

namespace Sholto.App.Decks;

/// <summary>See <see cref="IPlaybackRequests"/>. A playing, scratch-capable deck is not paused at once: the
/// request goes to the scratch engine, which runs a vinyl-style brake (speed ramps to zero, pitch falling)
/// and pauses when the platter "stops". Any other deck toggles play. During a CUE or hot-cue preview PLAY instead latches
/// it (see <see cref="Previews.IDeckPreview.Latch"/>): the deck keeps playing after the button is released.
/// While a new track loads over a stopped deck, PLAY is for the new track: the deck waits, and starts it when it lands. The
/// old track is never started under the new title; if it is still playing, PLAY stops it.</summary>
public sealed class PlaybackRequests(IDecks decks) : IPlaybackRequests
{
    private readonly IDecks _decks = decks;

    public event Action<int>? BrakePauseRequested;

    public void OnPlayPressed(int deck)
    {
        var d = _decks.DeckFor(deck);
        if (d.Preview.Latch()) return;
        bool moving = d.Loading.IsPlaying || d.IsScratching;
        if (moving && d.Scratch.CanScratch)
        {
            BrakePauseRequested?.Invoke(deck);
            return;
        }
        if (!moving && d.Contents is DeckContents.Loading or DeckContents.LoadingOverOld) d.TogglePlayWaiting();
        else d.Transport.TogglePlay();
    }
}
