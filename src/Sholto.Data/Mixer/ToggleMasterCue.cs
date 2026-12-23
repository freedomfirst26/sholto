using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>Flip MASTER CUE.</summary>
public readonly record struct ToggleMasterCue(Origin Origin) : ICommand;
