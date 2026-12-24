using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests.PioneerDdj;

/// <summary>What the deck buttons that only some units have do, for an <see cref="ExpectedDevice"/>.</summary>
public sealed class DeckButtons
{
    public ControllerEvent In(int deck) => new ControllerEvent.LoopIn(deck);
    public ControllerEvent Out(int deck) => new ControllerEvent.LoopOut(deck);
    public ControllerEvent FourBeat(int deck) => new ControllerEvent.BeatLoopToggle(deck, Bars: 4);
    public ControllerEvent InAdjust(int deck) => new ControllerEvent.LoopAdjust(deck, LoopEdge.In);
    public ControllerEvent OutAdjust(int deck) => new ControllerEvent.LoopAdjust(deck, LoopEdge.Out);
    public ControllerEvent ReloopExit(int deck) => new ControllerEvent.Reloop(deck, ExitsRunningLoop: true);
    public ControllerEvent ActiveLoop(int deck) => new ControllerEvent.Reloop(deck);
    public ControllerEvent Previous(int deck) => new ControllerEvent.CueLoopCall(deck, CallDirection.Previous);
    public ControllerEvent Next(int deck) => new ControllerEvent.CueLoopCall(deck, CallDirection.Next);
    public ControllerEvent Memory(int deck) => new ControllerEvent.MemorySave(deck);
    public ControllerEvent Delete(int deck) => new ControllerEvent.MemoryDelete(deck);
    public ControllerEvent KeyLock(int deck) => new ControllerEvent.KeyShiftPad(deck, 0, Pressed: true);
    public ControllerEvent Drums(int deck) => new ControllerEvent.StemToggle(deck, Group: 0);
    public ControllerEvent Vocals(int deck) => new ControllerEvent.StemToggle(deck, Group: 1);
    public ControllerEvent Instrumental(int deck) => new ControllerEvent.StemToggle(deck, Group: 2);
}
