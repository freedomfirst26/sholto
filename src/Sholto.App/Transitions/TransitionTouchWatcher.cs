using Microsoft.Extensions.Options;
using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="ITransitionTouchWatcher"/>
public sealed class TransitionTouchWatcher(IDecks decks, IOptions<TransitionOptions> options) : ITransitionTouchWatcher
{
    private const int Lanes = 3;

    private readonly IDecks _decks = decks;
    private readonly double _deadZone = options.Value.TouchDeadZone;

    // Per deck and lane.
    private readonly double[,] _eq = new double[IDecks.Count, Lanes];
    private readonly double[,] _stemLevel = new double[IDecks.Count, Lanes];
    private readonly bool[,] _stemActive = new bool[IDecks.Count, Lanes];
    private readonly double[] _gain = new double[IDecks.Count];
    private readonly bool[][] _eqTouched = [new bool[Lanes], new bool[Lanes]];
    private readonly bool[][] _stemTouched = [new bool[Lanes], new bool[Lanes]];

    public void Baseline()
    {
        for (int deck = 0; deck < IDecks.Count; deck++)
        {
            var session = _decks.DeckFor(deck);
            _gain[deck] = session.MixGain;
            for (int lane = 0; lane < Lanes; lane++)
            {
                _eq[deck, lane] = session.Effects.EqPosition(lane);
                (_stemActive[deck, lane], _stemLevel[deck, lane]) = Stem(session, lane);
            }
        }
    }

    public TransitionTouches Poll(int deck)
    {
        var session = _decks.DeckFor(deck);
        for (int lane = 0; lane < Lanes; lane++)
        {
            _eqTouched[deck][lane] = Moved(session.Effects.EqPosition(lane), _eq[deck, lane]);
            var (active, level) = Stem(session, lane);
            _stemTouched[deck][lane] = active != _stemActive[deck, lane] || Moved(level, _stemLevel[deck, lane]);
        }
        return new TransitionTouches(deck, _eqTouched[deck], _stemTouched[deck], Moved(session.MixGain, _gain[deck]));
    }

    private bool Moved(double now, double was) => Math.Abs(now - was) > _deadZone;

    private (bool Active, double Level) Stem(IDeckSession session, int group) => group switch
    {
        0 => (session.DrumsActive, session.DrumsLevel),
        1 => (session.VocalsActive, session.VocalsLevel),
        _ => (session.InstrumentalActive, session.InstrumentalLevel),
    };
}
