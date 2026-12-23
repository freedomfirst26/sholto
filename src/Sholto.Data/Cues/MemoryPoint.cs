using Sholto.Data.Mixer;

namespace Sholto.Data.Cues;

/// <summary>One saved point on a track: a memory cue (a single position, <see cref="EndSec"/> null) or a
/// saved loop (start and end). Unlimited per track, coloured, with an optional name; positions in track
/// seconds. At most one saved loop per track is the active loop (<see cref="IsActiveLoop"/>): it engages by
/// itself when playback reaches its start with no loop running.</summary>
public readonly record struct MemoryPoint(int Id, double StartSec, double? EndSec, CueColour Colour, string? Name, bool IsActiveLoop)
{
    /// <summary>The longest name an interface lets the DJ give a memory cue, a saved loop or a hot cue.</summary>
    public const int MaxNameLength = 64;

    /// <summary>True for a saved loop (it has an end), false for a memory cue.</summary>
    public bool IsLoop => EndSec is not null;
}
