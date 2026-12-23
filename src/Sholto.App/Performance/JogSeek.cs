using Sholto.App.Audio.Decks;
using Sholto.App.Decks;

namespace Sholto.App.Performance;

/// <summary>See <see cref="IJogSeek"/>. A looping deck's seek stays inside its loop (see <see cref="Seek"/>).</summary>
public sealed class JogSeek(IDecks decks, IJogRecencyReader recency) : IJogSeek
{
    private readonly IDecks _decks = decks;
    private readonly IJogRecencyReader _recency = recency;
    private double _pending1, _pending2;

    public void Add(int deck, double seconds)
    {
        if (deck == 0) _pending1 += seconds; else _pending2 += seconds;
    }

    public double PendingSeconds(int deck) => deck == 0 ? _pending1 : _pending2;

    public void Flush(double scale)
    {
        if (_pending1 != 0) { Seek(_decks.Deck1, _pending1 * scale); _pending1 = 0; }
        if (_pending2 != 0) { Seek(_decks.Deck2, _pending2 * scale); _pending2 = 0; }
    }

    /// <summary>One relative seek. On a deck playing inside its loop the target is folded back into the loop by whole
    /// periods: the nudge shifts the deck's phase by exactly the turn (lining a looping deck up with the other one)
    /// while the loop keeps its in and out, and the playhead never leaves it. A playhead still before loop-in seeks
    /// as usual and plays on into the loop.</summary>
    private void Seek(IDeckSession deck, double seconds)
    {
        if (deck.Looping.ActiveLoopStartSec() is { } start && deck.Looping.ActiveLoopEndSec() is { } end && end > start)
        {
            double now = deck.PlaybackSeconds;
            if (now >= start && now < end)
            {
                double period = end - start;
                double into = (now + seconds - start) % period;
                if (into < 0) into += period;
                seconds = start + into - now;
            }
        }
        deck.Transport.SeekRelative(seconds);
    }

    public void UpdateScrubbing(DateTime now)
    {
        _decks.Deck1.IsScrubbing = _recency.LastJoggedDeck == 1 && (now - _recency.LastJogAt) < _recency.ActiveJogWindow;
        _decks.Deck2.IsScrubbing = _recency.LastJoggedDeck == 2 && (now - _recency.LastJogAt) < _recency.ActiveJogWindow;
    }
}
