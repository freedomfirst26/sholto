using Sholto.Data.Messaging;

namespace Sholto.Data.BeatFx;

/// <summary>Switch the Beat FX unit on if it is off, off if it is on (FX ON/OFF). Switching off lets echo and reverb
/// tails ring out.</summary>
public readonly record struct ToggleBeatFx(Origin Origin) : ICommand;
