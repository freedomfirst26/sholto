using Sholto.Data.Analysis;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.VocalClash;

namespace Sholto.App.Decks;

/// <summary>Executes the per-deck tuning, key lock and vocal-bar edits: the half/double BPM override, reset to analysis,
/// the BPM and grid steppers, opening and closing the tune editor, a grid click, the key lock flip, and the hand edits of
/// the green vocal bars ("Not vocals" on one bar and "Restore detected vocals"). Thin: each calls the
/// matching method on the deck's session or its ports. Depends only on <see cref="IDecks"/>, so it is testable with a
/// fake deck.</summary>
public sealed class DeckTuningCommandHandlers(IDecks decks) :
    ICommandHandler<ChangeBpmMultiplier>,
    ICommandHandler<ResetDeckToAnalysis>,
    ICommandHandler<AdjustBpm>,
    ICommandHandler<NudgeGridFine>,
    ICommandHandler<ToggleTuneEditor>,
    ICommandHandler<CloseTuneEditor>,
    ICommandHandler<ClickGrid>,
    ICommandHandler<ToggleKeyLock>,
    ICommandHandler<ShiftKey>,
    ICommandHandler<ResetKeyShift>,
    ICommandHandler<EraseVocalRegion>,
    ICommandHandler<RestoreVocalRegions>
{
    private readonly IDecks _decks = decks;

    public void Handle(in ChangeBpmMultiplier command)
    {
        var deck = _decks.DeckFor(command.Deck);
        switch (command.Op)
        {
            case BpmMultiplierOp.Toggle: deck.ToggleBpmOverride(); break;
            case BpmMultiplierOp.Halve: deck.HalveBpm(); break;
            case BpmMultiplierOp.Double: deck.DoubleBpm(); break;
            case BpmMultiplierOp.Reset: deck.ResetBpmMultiplier(); break;
        }
    }

    public void Handle(in ResetDeckToAnalysis command) => _decks.DeckFor(command.Deck).ResetToAnalysis();

    public void Handle(in AdjustBpm command) => _decks.DeckFor(command.Deck).Beatgrid.AdjustBpm(command.Delta);

    public void Handle(in NudgeGridFine command) => _decks.DeckFor(command.Deck).Beatgrid.NudgeGridFine(command.Seconds);

    public void Handle(in ToggleTuneEditor command) => _decks.DeckFor(command.Deck).ToggleEdit();

    public void Handle(in CloseTuneEditor command) => _decks.DeckFor(command.Deck).CloseEdit();

    public void Handle(in ClickGrid command) => _decks.DeckFor(command.Deck).OnGridClick(command.Seconds);

    /// <summary>The deck raises <see cref="DeckChange.KeyLock"/> (and so <see cref="DeckKeyLockChanged"/> on the bus)
    /// only when the value changes.</summary>
    public void Handle(in ToggleKeyLock command) => _decks.DeckFor(command.Deck).ToggleKeyLock();

    /// <summary>The deck raises <see cref="DeckChange.KeyShift"/> only when the key moves (not at its limit).</summary>
    public void Handle(in ShiftKey command) => _decks.DeckFor(command.Deck).ShiftKey(command.Semitones);

    public void Handle(in ResetKeyShift command) => _decks.DeckFor(command.Deck).ResetKeyShift();

    /// <summary>The deck's vocal-edit port saves the edit and re-sets the bars; the waveform and the vocal-clash forecast
    /// follow from the resulting vocal-regions change.</summary>
    public void Handle(in EraseVocalRegion command) =>
        _decks.DeckFor(command.Deck).VocalEdits.EraseVocalRegion(command.StartSec, command.EndSec);

    public void Handle(in RestoreVocalRegions command) =>
        _decks.DeckFor(command.Deck).VocalEdits.RestoreVocalRegions();
}
