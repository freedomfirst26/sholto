namespace Sholto.Interface.Controller.Midi;

public readonly record struct NoteEvent(int Channel, int Key, int Velocity, bool IsDown);
