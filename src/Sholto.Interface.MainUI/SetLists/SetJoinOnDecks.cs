using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>While a set is looked at and two neighbours of it are on the two decks, the join between them, so both decks can
/// show where it sits. The set list view model says which set is on screen. Events arrive on the app thread.</summary>
public sealed class SetJoinOnDecks : IEventHandler<DeckContentChanged>
{
    private readonly string?[] _onDeck = new string?[2];
    private SetListDetail? _set;
    private SetJoinAhead? _join;

    public SetJoinOnDecks(IEventSubscriber subscriber)
    {
        subscriber.Subscribe<DeckContentChanged>(this);
    }

    /// <summary><see cref="Join"/> is another one, or gone.</summary>
    public event Action? Changed;

    public SetJoinAhead? Join => _join;

    /// <summary>The set on screen; null while the Track List is.</summary>
    public void Show(SetListDetail? set)
    {
        _set = set;
        Update();
    }

    void IEventHandler<DeckContentChanged>.Handle(in DeckContentChanged e)
    {
        if (e.Deck < 0 || e.Deck >= _onDeck.Length) return;
        _onDeck[e.Deck] = e.IsLoaded ? e.Track?.FilePath : null;
        Update();
    }

    private void Update()
    {
        var join = Find();
        if (join == _join) return;
        _join = join;
        Changed?.Invoke();
    }

    /// <summary>The first join, from the top of the set, whose two songs are the ones on the decks, either way round.</summary>
    private SetJoinAhead? Find()
    {
        if (_set is null || _onDeck[0] is not { } first || _onDeck[1] is not { } second) return null;
        for (var i = 0; i + 1 < _set.Songs.Count; i++)
        {
            if (_set.Songs[i].ToNext is not { LengthBars: > 0 } join) continue;
            var (from, to) = (_set.Songs[i].Song.FilePath, _set.Songs[i + 1].Song.FilePath);
            if (from == first && to == second) return new SetJoinAhead(0, 1, join.FromBar, join.ToBar, join.LengthBars);
            if (from == second && to == first) return new SetJoinAhead(1, 0, join.FromBar, join.ToBar, join.LengthBars);
        }
        return null;
    }
}
