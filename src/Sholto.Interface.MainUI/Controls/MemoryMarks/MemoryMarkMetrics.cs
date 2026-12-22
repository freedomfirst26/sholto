namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>Where the memory marks sit on the scrolling waveform, in logical pixels: shared by the painter that
/// draws them and the hit tester that finds them under the mouse, so a click lands where the mark is drawn.
/// Only constants (layout pixels).</summary>
public sealed class MemoryMarkMetrics
{
    /// <summary>Hot-cue pads per deck.</summary>
    public const int HotCuePadCount = 8;

    /// <summary>Top of the saved-loop bracket bar, just below the beat ticks (0-5 px).</summary>
    public const float BracketTop = 6f;

    /// <summary>Height of the saved-loop bracket bar.</summary>
    public const float BracketHeight = 7f;

    /// <summary>Top of a memory cue's flag; its line runs from here to the bottom.</summary>
    public const float FlagTop = 16f;

    /// <summary>Width of a memory cue's flag, to the right of its line.</summary>
    public const float FlagWidth = 13f;

    /// <summary>Height of a memory cue's flag.</summary>
    public const float FlagHeight = 11f;

    /// <summary>Widest a named hot-cue tab may grow (number, space, name), to the right of its line.</summary>
    public const float HotCueTabMaxWidth = 150f;

    /// <summary>Width of a running-loop drag handle, centred on the loop edge.</summary>
    public const float HandleWidth = 6f;

    /// <summary>Height of a running-loop drag handle, centred vertically.</summary>
    public const float HandleHeight = 22f;

    /// <summary>Height of a memory cue's triangle on the minimap's top edge.</summary>
    public const double MinimapCueHeight = 5.2;

    /// <summary>Height of a saved loop's bar on the minimap's bottom edge.</summary>
    public const double MinimapLoopBarHeight = 3;

    /// <summary>How far from a mark the mouse may be and still grab it.</summary>
    public const float HitRadius = 6f;

    /// <summary>How far the mouse must move after a press before the press becomes a drag (else it is a click).</summary>
    public const float DragThreshold = 3f;
}
