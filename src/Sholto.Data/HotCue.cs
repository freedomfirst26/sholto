namespace Sholto.Data;

/// <summary>A saved hot cue: pad 0-7, position in track seconds, and its colour.</summary>
/// <param name="Name">The DJ's own name for the cue (saved), or null.</param>
/// <param name="AutoName">The name derived from the section the cue sits in ("DROP 1"); live, never saved.</param>
public readonly record struct HotCue(
    int Pad, double PositionSec, CueColour Colour, string? Name = null, string? AutoName = null)
{
    /// <summary>What to show: the DJ's name when there is one, else the automatic one, else null.</summary>
    public string? Label => Name ?? AutoName;
}
