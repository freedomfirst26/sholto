namespace Sholto.Interface.Bench.Soak;

/// <summary>The shape of the soak: the render block, the control script and the allocating thread.</summary>
public sealed class SoakOptions
{
    /// <summary>Frames each render call asks for.</summary>
    public int FramesPerBlock { get; set; } = 128;

    /// <summary>Output channels: 4 is master and headphone cue.</summary>
    public int Channels { get; set; } = 4;

    /// <summary>The whole session when neither --hours nor --minutes is given, shared equally between its runs.</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(10);

    public TimeSpan ReportInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>How often the control thread wakes.</summary>
    public TimeSpan ControlTick { get; set; } = TimeSpan.FromMilliseconds(10);

    /// <summary>Time between one pressed control and the next.</summary>
    public TimeSpan PressInterval { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>Time between one load on the last deck and the next.</summary>
    public TimeSpan LoadInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Length of each generated track and stem.</summary>
    public double TrackSeconds { get; set; } = 60;

    /// <summary>Seed of the control script, so that two runs press the same controls in the same order.</summary>
    public int Seed { get; set; } = 1;

    /// <summary>Bytes of small objects kept alive under the steady garbage.</summary>
    public long StandingBytes { get; set; } = 150 * 1024 * 1024;

    /// <summary>Size of each small object the allocating thread makes.</summary>
    public int ObjectBytes { get; set; } = 1024;

    public int GarbageBytesPerStep { get; set; } = 1024 * 1024;

    public TimeSpan GarbageStep { get; set; } = TimeSpan.FromMilliseconds(10);

    public int LastingBytes { get; set; } = 10 * 1024 * 1024;

    public TimeSpan LastingInterval { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>Batches of lasting objects kept before the oldest is let go, so that hours of soak do not fill the memory.</summary>
    public int LastingBatchesKept { get; set; } = 20;

    /// <summary>Length of audio the track-sized array would hold, in seconds.</summary>
    public double TrackArraySeconds { get; set; } = 300;

    public TimeSpan TrackArrayInterval { get; set; } = TimeSpan.FromSeconds(3);

    public int TrackArraysKept { get; set; } = 2;

    /// <summary>The native engine passes when its longest gap is at most this many times the control's.</summary>
    public double GapLimitRatio { get; set; } = 2.0;
}
