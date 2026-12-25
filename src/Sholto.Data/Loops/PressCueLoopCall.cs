using Sholto.Data.Cues;
using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>CUE/LOOP CALL ◀ / ▶. With a loop running: halve / double it. Otherwise jump to the previous /
/// next memory point (no wrap). Calling a memory cue seeks there and keeps the deck playing or paused;
/// calling a saved loop seeks to its start and engages it.</summary>
public readonly record struct PressCueLoopCall(int Deck, CallDirection Direction, Origin Origin) : IDeckCommand;
