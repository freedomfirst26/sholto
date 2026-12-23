namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Tells whether a jump has arrived.</summary>
public interface IPlayheadLanding
{
    /// <summary>The deck's playhead is at <paramref name="target"/> seconds, or has played on from it since the jump.</summary>
    bool HasLanded(int deck, double target);

    /// <summary>The same for a jump into a loop, whose playhead may already have come round: anywhere inside it counts.</summary>
    bool HasLandedInLoop(int deck, double start, double end);
}
