using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="ITransitionWindowFactory"/>. Both parameters are null while set lists are off.</summary>
public sealed class TransitionWindowFactory(SetPlayViewModel? setPlay = null, SetJoinOnDecks? onDecks = null) : ITransitionWindowFactory
{
    private readonly SetPlayViewModel? _setPlay = setPlay;
    private readonly SetJoinOnDecks? _onDecks = onDecks;

    public event Action? Changed
    {
        add
        {
            if (_setPlay is not null) _setPlay.JoinAheadChanged += value;
            if (_onDecks is not null) _onDecks.Changed += value;
        }
        remove
        {
            if (_setPlay is not null) _setPlay.JoinAheadChanged -= value;
            if (_onDecks is not null) _onDecks.Changed -= value;
        }
    }

    public WaveformTransitionWindow? Create(TransitionChanged t, int deck, DeckBarClock clock)
    {
        if (!clock.HasGrid) return null;
        if (t.Stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running)
            return Line(t.FromDeck, t.ToDeck, t.FromBar, t.ToBar, deck) is { } bar
                ? new WaveformTransitionWindow(t.Stage, clock.Seconds(bar), clock.Seconds(bar + Math.Max(0, t.LengthBars)), t.BarsToGo, t.BeatsToGo, deck == t.FromDeck)
                : null;

        // The followed set decides; with none followed, the set the DJ is looking at.
        var ahead = _setPlay is { IsPlaying: true } ? _setPlay.JoinAhead : _onDecks?.Join;
        return ahead is { } join && Line(join.FromDeck, join.ToDeck, join.FromBar, join.ToBar, deck) is { } planned
            ? new WaveformTransitionWindow(TransitionStage.Armed, clock.Seconds(planned), clock.Seconds(planned + join.LengthBars), 0, 0, deck == join.FromDeck,
                ShowCountdown: false)
            : null;
    }

    /// <summary>The bar the line sits on for this deck; null when it is neither of the two.</summary>
    private int? Line(int fromDeck, int toDeck, int fromBar, int toBar, int deck) =>
        deck == fromDeck ? fromBar : deck == toDeck ? toBar : null;
}
