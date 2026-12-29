using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Stop following the set list; no deck is touched. Command.</summary>
public readonly record struct StopSetList(Origin Origin) : ICommand;
