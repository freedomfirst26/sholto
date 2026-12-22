using Sholto.Data.Messaging;

namespace Sholto.Data.Library;

/// <summary>Tag a track. The outcome is reported by <see cref="TagAddAttempted"/>.</summary>
public readonly record struct AddTagToTrack(Guid TrackId, string Name, Origin Origin) : ICommand;
