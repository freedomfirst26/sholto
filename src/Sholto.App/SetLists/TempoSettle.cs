using Microsoft.Extensions.Options;
using Sholto.App.Decks;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ITempoSettle"/>
/// <remarks>One equal step each time the deck crosses a bar line, over <see cref="SetListOptions.SettleBars"/>. It gives up when
/// the deck stops, or when the tempo is no longer what it last set: that is a hand on the fader, BEAT SYNC or another song.</remarks>
public sealed class TempoSettle(IDecks decks, IOptions<SetListOptions> options) : ITempoSettle
{
    private const int NoDeck = -1;

    // Smaller than any fader step; larger than the rounding of a tempo read back.
    private const double SameBpm = 1e-3;

    private readonly IDecks _decks = decks;
    private readonly SetListOptions _options = options.Value;

    private int _deck = NoDeck;
    private double _startBpm, _ownBpm, _lastBpm;
    private int _bar, _steps;

    public void Begin(int deck)
    {
        Cancel();
        var session = _decks.DeckFor(deck);
        _startBpm = _lastBpm = session.EffectiveBpm;
        _ownBpm = OwnBpm(session);
        if (_startBpm <= 0 || _ownBpm <= 0 || session.SectionGrid.BarPeriodSec <= 0) return;
        if (Math.Abs(_ownBpm - _startBpm) < SameBpm) return;
        _steps = 0;
        _bar = Bar(session);
        _deck = deck;
    }

    public void OnFrame()
    {
        if (_deck == NoDeck) return;
        var session = _decks.DeckFor(_deck);
        if (!session.Loading.IsPlaying || session.SectionGrid.BarPeriodSec <= 0
            || Math.Abs(session.EffectiveBpm - _lastBpm) > SameBpm || Math.Abs(OwnBpm(session) - _ownBpm) > SameBpm)
        {
            Cancel();
            return;
        }

        int bar = Bar(session);
        if (bar == _bar) return;
        _bar = bar;
        _steps++;
        bool last = _steps >= _options.SettleBars;
        session.MatchEffectiveBpm(last ? _ownBpm : _startBpm + (_ownBpm - _startBpm) * _steps / _options.SettleBars);
        _lastBpm = session.EffectiveBpm;
        if (last) Cancel();
    }

    public void Cancel() => _deck = NoDeck;

    /// <summary>The song's tempo with the fader in the middle: its half or double choice included. Taken from the effective BPM,
    /// not from SourceBpm times the multiplier: the deck's effective BPM counts a half or double twice (its playback speed has it
    /// too), and the target must be on the same scale as what <see cref="IDeckSession.MatchEffectiveBpm"/> matches.</summary>
    private double OwnBpm(IDeckSession deck)
    {
        double speed = deck.Tempo.PlaybackSpeed;
        return speed > 0 ? deck.EffectiveBpm * deck.BpmMultiplier / speed : 0;
    }

    private int Bar(IDeckSession deck)
    {
        var grid = deck.SectionGrid;
        return (int)Math.Floor((deck.PlaybackSeconds - grid.FirstDownbeatSec) / grid.BarPeriodSec);
    }
}
