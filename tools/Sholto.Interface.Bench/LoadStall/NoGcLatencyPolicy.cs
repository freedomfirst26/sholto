using Sholto.App.Memory;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Leaves the GC alone: the "before" side of a load-stall comparison (<c>load-stall --gc-policy-off</c>).</summary>
public sealed class NoGcLatencyPolicy : IGcLatencyPolicy
{
    /// <inheritdoc/>
    public void EnterPlaying() { }

    /// <inheritdoc/>
    public void LeavePlaying() { }
}
