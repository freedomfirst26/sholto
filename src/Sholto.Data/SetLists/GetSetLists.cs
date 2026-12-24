using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Every saved set list, newest edit first.</summary>
public readonly record struct GetSetLists : IQuery<Task<IReadOnlyList<SetListSummary>>>;
