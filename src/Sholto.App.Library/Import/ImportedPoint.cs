using Sholto.Data.Mixer;

namespace Sholto.App.Library.Import;

/// <summary>One imported memory cue (<see cref="EndSec"/> null) or saved loop (<see cref="EndSec"/> set),
/// in track seconds, with its colour and optional name.</summary>
public sealed record ImportedPoint(double StartSec, double? EndSec, CueColour Colour, string? Name);
