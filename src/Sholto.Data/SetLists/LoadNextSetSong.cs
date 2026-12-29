using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Load the followed set's next song onto the deck that is not playing. Nothing plays and nothing is queued; ignored while that
/// deck plays, already holds the song, or no set is followed. Command.</summary>
public readonly record struct LoadNextSetSong(Origin Origin) : ICommand;
