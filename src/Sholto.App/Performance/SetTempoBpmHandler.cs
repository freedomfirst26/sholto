using Sholto.App.Decks;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.App.Performance;

/// <summary>Executes <see cref="SetTempoBpm"/>: sets the deck's tempo, then has the magnet respect it, so a held lock or an
/// automatic snap does not put the old tempo back.</summary>
public sealed class SetTempoBpmHandler(IDecks decks, IMagnetSnap magnet) : ICommandHandler<SetTempoBpm>
{
    private readonly IDecks _decks = decks;
    private readonly IMagnetSnap _magnet = magnet;

    public void Handle(in SetTempoBpm command)
    {
        if (_decks.DeckFor(command.Deck).SetEffectiveBpm(command.Bpm)) _magnet.Yield(command.Deck);
    }
}
