using Sholto.Data.Analysis;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.VocalClash;

namespace Sholto.Interface.MainUI.ViewModels;

public sealed class DeckTuneEditorCommands(int deck, ICommandSender sender) : IDeckTuneEditorCommands
{
    private readonly int _deck = deck;
    private readonly ICommandSender _sender = sender;

    private Origin Ui(string control, string gesture) =>
        new(InterfaceIds.MainUI, $"deck{_deck + 1}.{control}", gesture, _deck);

    public void ToggleEditor() => _sender.Send(new ToggleTuneEditor(_deck, Ui("bpm", "click")));

    public void CloseEditor() => _sender.Send(new CloseTuneEditor(_deck, Ui("tune-editor", "close")));

    public void ChangeBpm(BpmMultiplierOp op) =>
        _sender.Send(new ChangeBpmMultiplier(_deck, op, Ui("tune-editor.bpm-multiplier", "click")));

    public void AdjustBpm(double delta) =>
        _sender.Send(new AdjustBpm(_deck, delta, Ui("tune-editor.bpm", "step")));

    public void NudgeGridFine(double seconds) =>
        _sender.Send(new NudgeGridFine(_deck, seconds, Ui("tune-editor.grid", "nudge")));

    public void NudgeGrid(int beats) =>
        _sender.Send(new NudgeGrid(_deck, beats, Ui("tune-editor.grid", "nudge-beat")));

    public void ResetToAnalysis() =>
        _sender.Send(new ResetDeckToAnalysis(_deck, Ui("tune-editor.reset", "click")));

    public void ClickGrid(double seconds) => _sender.Send(new ClickGrid(_deck, seconds, Ui("waveform", "click")));

    public void EraseVocalRegion(double startSec, double endSec) =>
        _sender.Send(new EraseVocalRegion(_deck, startSec, endSec, Ui("waveform.vocal-bar", "context-menu")));

    public void RestoreVocalRegions() =>
        _sender.Send(new RestoreVocalRegions(_deck, Ui("waveform.vocal-bar", "context-menu")));

    // Stamped with the lock's guide target id (deck.keylock), not the deck-numbered control name the others use.
    public void ToggleKeyLock() =>
        _sender.Send(new ToggleKeyLock(_deck, new Origin(InterfaceIds.MainUI, "deck.keylock", "click", _deck)));
}
