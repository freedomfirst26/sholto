using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>LOOP IN. With no loop running: set a pending loop-in at the playhead (snapped to the nearest
/// beat); pressing it again moves it. With a loop running: move the loop-in to the playhead (refused if the
/// loop would get shorter than its minimum).</summary>
public readonly record struct PressLoopIn(int Deck, Origin Origin) : IDeckCommand;
