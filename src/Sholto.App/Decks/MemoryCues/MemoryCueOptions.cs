using Sholto.Data.Mixer;

namespace Sholto.App.Decks.MemoryCues;

/// <summary>How memory cues and saved loops are saved and called, supplied via the standard
/// <c>IOptions&lt;MemoryCueOptions&gt;</c> pipeline.</summary>
public sealed class MemoryCueOptions
{
    /// <summary>Snap a new memory cue, and a moved memory point's start or end, to the nearest beat (quantize);
    /// off keeps the raw position. A saved loop keeps the running loop's own edges.</summary>
    public bool SnapToBeat { get; set; } = true;

    /// <summary>The colour a new memory cue gets.</summary>
    public CueColour DefaultCueColour { get; set; } = CueColour.Red;

    /// <summary>The colour a new saved loop gets.</summary>
    public CueColour DefaultLoopColour { get; set; } = CueColour.Orange;

    /// <summary>How close to the playhead, in seconds, a memory point counts as "here": CUE/LOOP CALL skips it,
    /// MEMORY does not save a second cue on it, and DELETE with nothing called deletes it.</summary>
    public double CallToleranceSec { get; set; } = 0.05;
}
