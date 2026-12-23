using System.Runtime;

namespace Sholto.App.Memory;

/// <summary>The one place that sets the runtime's GC latency mode. <see cref="GCSettings"/> is a framework static, so
/// this is a forced static call; everything else goes through <see cref="IGcLatencyPolicy"/>, built once at the
/// composition root. <see cref="GCLatencyMode.SustainedLowLatency"/> needs concurrent GC, which the app turns on; under
/// real memory pressure the runtime may still block, so keeping RAM free matters too.</summary>
public sealed class GcLatencyPolicy : IGcLatencyPolicy
{
    private GCLatencyMode? _before;

    /// <inheritdoc/>
    public void EnterPlaying()
    {
        if (_before is not null) return;
        _before = GCSettings.LatencyMode;
        GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
    }

    /// <inheritdoc/>
    public void LeavePlaying()
    {
        if (_before is not { } before) return;
        GCSettings.LatencyMode = before;
        _before = null;
    }
}
