using Sholto.App.Memory;

namespace Sholto.App.Tests.Memory;

/// <summary>Counts what the governor asked of the GC policy.</summary>
public sealed class RecordingGcLatencyPolicy : IGcLatencyPolicy
{
    public int Entered { get; private set; }
    public int Left { get; private set; }

    public void EnterPlaying() => Entered++;

    public void LeavePlaying() => Left++;
}
