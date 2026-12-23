using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Delete a set list and its joins; the songs stay in the library. Command; answered by one
/// <see cref="SetListWriteFinished"/> with the same <paramref name="RequestId"/>.</summary>
public readonly record struct DeleteSetList(Guid RequestId, Guid SetListId, int Revision, Origin Origin) : ICommand;
