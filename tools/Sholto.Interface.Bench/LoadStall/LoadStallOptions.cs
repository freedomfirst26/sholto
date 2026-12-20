namespace Sholto.Interface.Bench.LoadStall;

/// <summary>The shape of the load-stall scenario: deck 1 plays while deck 2 loads a long track and switches to stems,
/// <see cref="Loads"/> times in a row, with a simulated sound card pulling the mix in real time.</summary>
public sealed class LoadStallOptions
{
    /// <summary>How many load + stem switches deck 2 does in a row, measured.</summary>
    public int Loads { get; set; } = 3;

    /// <summary>Loads run first (and reported, marked) to fill the sample-buffer pool: a session's first two loads allocate the
    /// arrays every later load reuses.</summary>
    public int WarmupLoads { get; set; } = 2;

    /// <summary>Length of the generated track deck 2 loads (and of each of its four stems), in seconds: a typical 5-minute track.</summary>
    public double TrackSeconds { get; set; } = 300;

    /// <summary>Length of the generated track deck 1 plays, in seconds; it loops nothing, so it must outlast the run.</summary>
    public double PlayingTrackSeconds { get; set; } = 120;

    /// <summary>Frames the simulated sound card asks for per callback: 960 is 20 ms at 48 kHz, the app's default period.</summary>
    public int FramesPerCallback { get; set; } = 960;

    /// <summary>How long deck 1 plays on after each load before the next starts, so a collection the load set off lands inside the
    /// measured window.</summary>
    public TimeSpan SettleTime { get; set; } = TimeSpan.FromSeconds(1);
}
