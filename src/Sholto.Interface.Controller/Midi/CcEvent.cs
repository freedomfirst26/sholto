namespace Sholto.Interface.Controller.Midi;

public readonly record struct CcEvent(int Channel, int Control, int Value);
