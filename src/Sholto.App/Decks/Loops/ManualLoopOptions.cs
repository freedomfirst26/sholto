namespace Sholto.App.Decks.Loops;

/// <summary>How manual LOOP IN / LOOP OUT and the loop edge adjust behave, supplied via the standard
/// <c>IOptions&lt;ManualLoopOptions&gt;</c> pipeline.</summary>
public sealed class ManualLoopOptions
{
    /// <summary>Snap LOOP IN, LOOP OUT and a dragged loop edge to the nearest beat (quantize); off keeps the raw
    /// playhead. The jog in IN / OUT ADJUST is never snapped.</summary>
    public bool SnapToBeat { get; set; } = true;

    /// <summary>The shortest loop moving an edge may leave, in seconds; a press or a jog tick that would make the
    /// loop shorter is refused.</summary>
    public double MinLengthSec { get; set; } = 0.010;

    /// <summary>How far one jog tick moves the loop edge in IN / OUT ADJUST, in seconds.</summary>
    public double AdjustSecsPerTick { get; set; } = 0.002;
}
