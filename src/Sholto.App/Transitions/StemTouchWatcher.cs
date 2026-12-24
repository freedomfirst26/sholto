using Microsoft.Extensions.Options;
using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="IStemTouchWatcher"/>
public sealed class StemTouchWatcher(IDecks decks, IOptions<TransitionOptions> options) : IStemTouchWatcher
{
    private readonly IDecks _decks = decks;
    private readonly double _deadZone = options.Value.TouchDeadZone;

    // By deck and stem group.
    private readonly bool[,] _active = new bool[IDecks.Count, StemGroups.Count];
    private readonly double[,] _level = new double[IDecks.Count, StemGroups.Count];

    public void Accept(int deck, int group)
    {
        var session = _decks.DeckFor(deck);
        _active[deck, group] = session.IsStemActive(group);
        _level[deck, group] = session.StemLevel(group);
    }

    public bool Moved(int deck, int group)
    {
        var session = _decks.DeckFor(deck);
        return session.IsStemActive(group) != _active[deck, group]
            || Math.Abs(session.StemLevel(group) - _level[deck, group]) > _deadZone;
    }
}
