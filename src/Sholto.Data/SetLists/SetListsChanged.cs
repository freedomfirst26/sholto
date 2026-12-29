using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>A set list was saved or deleted. Fact; published only for a real change.</summary>
public readonly record struct SetListsChanged(Guid SetListId, int Revision, bool Deleted) : IEvent;
