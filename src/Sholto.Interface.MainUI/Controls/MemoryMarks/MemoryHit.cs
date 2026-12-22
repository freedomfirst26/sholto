using Sholto.Data.Loops;

namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>What a press landed on: the kind of mark, the memory point's id (memory cues and saved loops), and
/// which running-loop edge (<see cref="MemoryHitKind.LoopHandle"/> only). <c>default</c> = nothing.</summary>
public readonly record struct MemoryHit(MemoryHitKind Kind, int Id, LoopEdge Edge)
{
    /// <summary>True when the press landed on something editable.</summary>
    public bool IsHit => Kind != MemoryHitKind.None;

    /// <summary>True when the hit is a memory point (a memory cue or any part of a saved loop).</summary>
    public bool IsPoint => Kind is MemoryHitKind.MemoryCue or MemoryHitKind.SavedLoop
        or MemoryHitKind.SavedLoopStart or MemoryHitKind.SavedLoopEnd;
}
