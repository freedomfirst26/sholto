namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>What a mark the memory painter places on the waveform stands for.</summary>
public enum MemoryMarkKind
{
    /// <summary>A memory cue: a line and a flag in its colour, its name beside the flag.</summary>
    MemoryCue,
    /// <summary>A saved loop: a bracket bar along the top, outlined when inactive, filled with a star when active.</summary>
    SavedLoop,
    /// <summary>A hot cue: a line and a numbered tab in its colour.</summary>
    HotCue,
    /// <summary>The pending loop-in (IN pressed, OUT not yet): a dashed line with an arrow tab.</summary>
    PendingLoopIn,
}
