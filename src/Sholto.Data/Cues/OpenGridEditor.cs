using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>Open the beatgrid tuning tool on the deck the grid edit targets.</summary>
public readonly record struct OpenGridEditor(Origin Origin) : ICommand;
