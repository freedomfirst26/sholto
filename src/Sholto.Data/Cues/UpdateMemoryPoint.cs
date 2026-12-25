using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>Change a memory point (matched by <see cref="MemoryPoint.Id"/>): move it, rename it, recolour it,
/// or make a saved loop the track's active loop. A moved start or end is snapped to the nearest beat when
/// snapping is on; a loop end at or before its start is refused.</summary>
public readonly record struct UpdateMemoryPoint(int Deck, MemoryPoint Point, Origin Origin) : IDeckCommand;
