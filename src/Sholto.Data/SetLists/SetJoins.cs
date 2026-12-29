using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Plan, change or clear joins of a set list, all or none. Command; answered by one
/// <see cref="SetListWriteFinished"/> with the same <paramref name="RequestId"/>.</summary>
public readonly record struct SetJoins(Guid RequestId, Guid SetListId, int Revision,
    IReadOnlyList<SetJoinDraft> Joins, Origin Origin) : ICommand;
