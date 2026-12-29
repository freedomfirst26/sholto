using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>LOOP OUT. With a pending loop-in: engage the loop from it to the playhead (snapped; at or before
/// the loop-in it takes one beat). With a loop running: move the loop-out to the playhead. If the playhead is
/// already at or past the new loop-out, the deck jumps back one loop length so it wraps at once. With no
/// pending loop-in and no loop it does nothing.</summary>
public readonly record struct PressLoopOut(int Deck, Origin Origin) : IDeckCommand;
