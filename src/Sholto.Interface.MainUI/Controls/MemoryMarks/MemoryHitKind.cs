namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>What the mouse is over on the waveform or the minimap, as far as memory editing goes.</summary>
public enum MemoryHitKind
{
    /// <summary>Nothing editable: the click falls through.</summary>
    None,
    /// <summary>A memory cue's flag or line: click calls it, drag moves it.</summary>
    MemoryCue,
    /// <summary>The middle of a saved loop's bracket: click calls it, drag moves the whole loop.</summary>
    SavedLoop,
    /// <summary>A saved loop's start end: drag moves the start.</summary>
    SavedLoopStart,
    /// <summary>A saved loop's end: drag moves the end.</summary>
    SavedLoopEnd,
    /// <summary>One of the running loop's drag handles: drag resizes the running loop.</summary>
    LoopHandle,
}
