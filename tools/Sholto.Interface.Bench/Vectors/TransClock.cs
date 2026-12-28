namespace Sholto.Interface.Bench.Vectors;

/// <summary>The deck clock the trans effect asks for its position and speed, set by the case.</summary>
internal sealed class TransClock
{
    public long PositionFrames { get; set; }

    public float Speed { get; set; } = 1f;
}
