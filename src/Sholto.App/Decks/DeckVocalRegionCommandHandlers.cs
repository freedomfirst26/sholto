using Sholto.Data.Messaging;
using Sholto.Data.VocalClash;

namespace Sholto.App.Decks;

/// <summary>Executes the hand edits of a deck's green vocal bars: "Not vocals" on one bar and "Restore detected
/// vocals". Thin: each calls the deck's vocal-edit port, which saves the edit and re-sets the bars (the waveform and the
/// vocal-clash forecast follow from the resulting vocal-regions change).</summary>
public sealed class DeckVocalRegionCommandHandlers(IDecks decks) :
    ICommandHandler<EraseVocalRegion>,
    ICommandHandler<RestoreVocalRegions>
{
    private readonly IDecks _decks = decks;

    public void Handle(in EraseVocalRegion command) =>
        _decks.DeckFor(command.Deck).VocalEdits.EraseVocalRegion(command.StartSec, command.EndSec);

    public void Handle(in RestoreVocalRegions command) =>
        _decks.DeckFor(command.Deck).VocalEdits.RestoreVocalRegions();
}
