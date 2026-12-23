namespace Sholto.Data.Loops;

/// <summary>An edge of the running loop: the loop-in or the loop-out (<see cref="None"/> = neither, e.g. no
/// edge is being adjusted).</summary>
public enum LoopEdge
{
    None,
    In,
    Out,
}
