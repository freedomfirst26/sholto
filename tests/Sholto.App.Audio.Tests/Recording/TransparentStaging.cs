using Sholto.App.Audio.Mixing;

namespace Sholto.App.Audio.Tests.Recording;

/// <summary>Gain staging that leaves the router's output as mixed: no headroom, no look-ahead delay, a ceiling no test signal
/// reaches. For tests of the routing maths (which deck lands on which channel at what gain), not of the staging itself
/// (that is <c>GainStagingTests</c>).</summary>
internal sealed class TransparentStaging
{
    public GainStagingOptions Options => new() { HeadroomDb = 0, LimiterLookaheadMs = 0, LimiterCeilingDb = 60 };
}
