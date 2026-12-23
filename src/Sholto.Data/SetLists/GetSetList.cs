using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>One set list with its songs and joins, or null when there is none with that id.</summary>
public readonly record struct GetSetList(Guid SetListId) : IQuery<Task<SetListDetail?>>;
