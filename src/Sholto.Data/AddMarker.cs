namespace Sholto.Data;

/// <summary>MEMORY: save the running loop as a saved loop, else a memory cue at the playhead.</summary>
public readonly record struct AddMarker(int Deck, Origin Origin) : ICommand;
