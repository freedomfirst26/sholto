namespace Sholto.App.Dsp;

/// <summary>
/// One-pole smoothing that actually arrives. A float one-pole <c>g += (t - g) * alpha</c> never reaches its
/// target: once <c>(t - g) * alpha</c> is under half a float step of <c>g</c> the sum rounds back to <c>g</c>,
/// so a gain heading for 1 sticks about <c>3e-8 / alpha</c> short (6.6e-5 for the EQ's alpha), and one heading
/// for 0 decays into subnormals and sticks there. <see cref="SmoothToward"/> lands exactly on the target when the
/// step would make no progress or the gap is under <see cref="SnapEpsilon"/>, so exact-target fast paths
/// (EQ unity, an off echo's input gain of 0) are reached again.
/// </summary>
public static class SmoothingExtensions
{
    /// <summary>Gap to the target under which a smoother snaps onto it (about -120 dB of a unity gain).</summary>
    public const float SnapEpsilon = 1e-6f;

    /// <summary>One step of a one-pole smoother from <paramref name="current"/> toward <paramref name="target"/>,
    /// snapped onto the target when it is reached for all practical purposes.</summary>
    public static float SmoothToward(this float current, float target, float alpha)
    {
        float next = current + (target - current) * alpha;
        return next == current || MathF.Abs(target - next) < SnapEpsilon ? target : next;
    }
}
