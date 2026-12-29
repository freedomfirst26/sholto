using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>Delete one memory point (memory cue or saved loop) by its id.</summary>
public readonly record struct DeleteMemoryPoint(int Deck, int Id, Origin Origin) : IDeckCommand;
