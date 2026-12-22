using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Bench.Scratch;

/// <summary>One thing the probe's scripted hand does to the platter, and when (ms from the start of the render).</summary>
public sealed record HandEvent(double AtMs, ControllerEvent Event);
