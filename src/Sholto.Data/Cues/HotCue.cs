using Sholto.Data.Mixer;

namespace Sholto.Data.Cues;

/// <summary>A saved hot cue: pad 0-7, position in track seconds, its colour, an optional name and how its pad triggers
/// (<see cref="HotCueTriggerMode.Play"/> unless set otherwise).</summary>
public readonly record struct HotCue(int Pad, double PositionSec, CueColour Colour, string? Name = null,
    HotCueTriggerMode Mode = HotCueTriggerMode.Play);
