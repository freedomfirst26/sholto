using Sholto.Data.Messaging;

namespace Sholto.Data.Library;

/// <summary>A tag was created from a <see cref="CreateTag"/> (not published when it already existed).</summary>
public readonly record struct TagCreated(string Name) : IEvent;
