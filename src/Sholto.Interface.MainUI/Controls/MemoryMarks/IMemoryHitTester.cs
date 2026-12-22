using Sholto.Data.Cues;

namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>Finds the memory mark under the mouse: pure geometry over what the painters draw. A mark is grabbed
/// within <see cref="MemoryMarkMetrics.HitRadius"/> pixels; a running-loop handle wins over a saved-loop end, a
/// saved-loop end over a memory cue, a memory cue over the middle of a saved loop. Hot cues and the pending loop-in
/// are not edited with the mouse.</summary>
internal interface IMemoryHitTester
{
    /// <summary>The hit on the scrolling waveform at (<paramref name="x"/>, <paramref name="y"/>), given the marks
    /// the memory painter laid out and the running loop's edges on screen (null with no loop running).</summary>
    MemoryHit Waveform(IReadOnlyList<MemoryMark> marks, double? loopStartX, double? loopEndX, double x, double y, double height);

    /// <summary>The hit on the minimap: memory cues are triangles on the top edge, saved loops bars on the bottom
    /// edge (a whole-track strip <paramref name="width"/> wide and <paramref name="height"/> high).</summary>
    MemoryHit Minimap(MemoryPoint[]? points, double trackSeconds, double width, double height, double x, double y);
}
