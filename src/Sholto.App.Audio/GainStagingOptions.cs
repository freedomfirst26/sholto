namespace Sholto.App.Audio;

/// <summary>
/// The output's gain staging: one deliberate headroom gain and the bus limiters, all applied once in the router.
///
/// Every SoundFlow component's own centre pan (-3 dB each) is cancelled to exactly unity (see
/// <see cref="SoundComponentUnityGainExtensions"/>), so a deck reaches the router at the level its trim and EQ leave it.
/// <see cref="HeadroomDb"/> is then the only fixed gain between a deck and the device: a track mastered to 0 dBFS, at Trim
/// centre, fader up and crossfader on its side, peaks at <see cref="HeadroomDb"/> on master (and on the phones when cued).
/// Before this, four accidental pan stages put the same deck at -12 dB live and -9 dB in Bench.
/// </summary>
public sealed class GainStagingOptions
{
    /// <summary>Fixed gain on both buses (master ch1-2, headphones ch3-4), in dB. -6 dB leaves room for two full decks blended
    /// at the crossfader centre, or one deck with +6 dB of EQ, before the limiter has to act.</summary>
    public double HeadroomDb { get; set; } = -6.0;

    /// <summary>The most either bus may output, in dBFS. The limiter holds every sample at or under it.</summary>
    public double LimiterCeilingDb { get; set; } = -1.0;

    /// <summary>How far the limiter looks ahead, in ms: the gain starts falling this long before a peak arrives, so it is
    /// never cut off sharply. It is also the latency the limiter adds to both buses.</summary>
    public double LimiterLookaheadMs { get; set; } = 1.5;

    /// <summary>Time constant of the gain's recovery after a peak has passed, in ms.</summary>
    public double LimiterReleaseMs { get; set; } = 80.0;
}
