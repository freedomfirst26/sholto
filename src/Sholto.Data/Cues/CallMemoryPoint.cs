using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>Call one memory point by its id (e.g. a click on its flag or its row): a memory cue seeks there,
/// a saved loop seeks to its start and engages.</summary>
public readonly record struct CallMemoryPoint(int Deck, int Id, Origin Origin) : IDeckCommand;
