using Sholto.Data.Messaging;

namespace Sholto.Data.Library;

/// <summary>A crate was created from a <see cref="CreateCrate"/> (not published when it already existed).</summary>
public readonly record struct CrateCreated(string Name) : IEvent;
