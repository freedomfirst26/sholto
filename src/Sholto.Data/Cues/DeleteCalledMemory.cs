using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>DELETE: delete the saved loop that is running, else the memory point CUE/LOOP CALL last jumped
/// to, else a memory point right at the playhead; else nothing.</summary>
public readonly record struct DeleteCalledMemory(int Deck, Origin Origin) : IDeckCommand;
