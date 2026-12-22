using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>MEMORY saved a point on a deck at <see cref="Seconds"/>: a saved loop when <see cref="IsLoop"/>,
/// else a memory cue (a toast-worthy fact).</summary>
public readonly record struct MarkerAdded(int Deck, double Seconds, bool IsLoop = false) : IEvent;
