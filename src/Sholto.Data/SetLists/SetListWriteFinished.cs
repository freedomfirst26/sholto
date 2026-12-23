using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>The answer to one <see cref="SaveSetList"/>, <see cref="SetJoins"/> or <see cref="DeleteSetList"/>: exactly one
/// per write, on the app thread, after the save. Fact.</summary>
/// <param name="Problem">What was wrong, in words; empty when the write worked.</param>
/// <param name="Detail">The set as it is stored now, when there is one to show.</param>
public readonly record struct SetListWriteFinished(Guid RequestId, SetListWriteResult Result, string Problem, SetListDetail? Detail) : IEvent;
