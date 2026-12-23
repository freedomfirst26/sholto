using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Play a set list from one of its places. Command.</summary>
/// <param name="FromEntryId">Empty: from the first song.</param>
public readonly record struct StartSetList(Guid SetListId, Guid FromEntryId, Origin Origin) : ICommand;
