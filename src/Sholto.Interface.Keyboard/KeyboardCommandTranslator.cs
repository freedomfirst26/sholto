using Sholto.Data.BeatFx;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;

namespace Sholto.Interface.Keyboard;

/// <summary>P plays or pauses, T queues the deck to come in on the other deck's next phrase line (again
/// cancels), 1 and 2 load the highlighted track, M is MEMORY (saves the running loop as a
/// saved loop, else a memory cue at the playhead), I / O are LOOP IN / LOOP OUT, L reloops, [ / ] are CUE/LOOP
/// CALL back / forward, Backspace deletes the called memory point, G opens the grid editor, C toggles the
/// deck's headphone cue, K toggles the deck's Key lock, Ctrl+Z undoes the last load. Beat FX: F switches it on or off,
/// E / R pick the previous / next effect, , / . halve / double its beats (through the shared BEAT arrows command, so they
/// steer whatever was touched last), - / = lower / raise its level, V cycles its channel 1 → 2 → 1&amp;2. Each command is stamped with the key it came from.</summary>
internal sealed class KeyboardCommandTranslator(ICommandSender sender) : IKeyboardCommandTranslator
{
    private readonly ICommandSender _sender = sender;

    public void Translate(in KeyboardGesture g)
    {
        var origin = new Origin(InterfaceIds.Keyboard, g.ControlId, g.Id, g.Deck);
        switch (g.Id)
        {
            case KeyboardGestureIds.PlayPress: _sender.Send(new TogglePlay(g.Deck, origin)); break;
            case KeyboardGestureIds.PlayQueue: _sender.Send(new QueueTransition(g.Deck, origin)); break;
            case KeyboardGestureIds.LoadPress: _sender.Send(new LoadSelectedIntoDeck(g.Deck, origin)); break;
            case KeyboardGestureIds.MarkerAdd: _sender.Send(new AddMarker(g.Deck, origin)); break;
            case KeyboardGestureIds.GridEditOpen: _sender.Send(new OpenGridEditor(origin)); break;
            case KeyboardGestureIds.HeadphoneCueToggle: _sender.Send(new ToggleHeadphoneCue(g.Deck, origin)); break;
            case KeyboardGestureIds.LoadUndo: _sender.Send(new UndoLastLoad(origin)); break;
            case KeyboardGestureIds.LoopIn: _sender.Send(new PressLoopIn(g.Deck, origin)); break;
            case KeyboardGestureIds.LoopOut: _sender.Send(new PressLoopOut(g.Deck, origin)); break;
            case KeyboardGestureIds.Reloop: _sender.Send(new Reloop(g.Deck, origin)); break;
            case KeyboardGestureIds.CueLoopCallPrevious: _sender.Send(new PressCueLoopCall(g.Deck, CallDirection.Previous, origin)); break;
            case KeyboardGestureIds.CueLoopCallNext: _sender.Send(new PressCueLoopCall(g.Deck, CallDirection.Next, origin)); break;
            case KeyboardGestureIds.DeleteCalledMemory: _sender.Send(new DeleteCalledMemory(g.Deck, origin)); break;
            case KeyboardGestureIds.KeyLockToggle: _sender.Send(new ToggleKeyLock(g.Deck, origin)); break;
            case KeyboardGestureIds.BeatFxToggle: _sender.Send(new ToggleBeatFx(origin)); break;
            case KeyboardGestureIds.BeatFxSelectPrevious: _sender.Send(new StepBeatFxSelect(-1, origin)); break;
            case KeyboardGestureIds.BeatFxSelectNext: _sender.Send(new StepBeatFxSelect(+1, origin)); break;
            case KeyboardGestureIds.BeatFxShorter: _sender.Send(new ChangeBeatFxLength(Origin.NoDeck, -1, origin)); break;
            case KeyboardGestureIds.BeatFxLonger: _sender.Send(new ChangeBeatFxLength(Origin.NoDeck, +1, origin)); break;
            case KeyboardGestureIds.BeatFxLevelDown: _sender.Send(new NudgeBeatFxLevel(-1, origin)); break;
            case KeyboardGestureIds.BeatFxLevelUp: _sender.Send(new NudgeBeatFxLevel(+1, origin)); break;
            case KeyboardGestureIds.BeatFxChannel: _sender.Send(new CycleBeatFxChannel(origin)); break;
        }
    }
}
