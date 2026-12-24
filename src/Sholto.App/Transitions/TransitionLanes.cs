using Sholto.App.Dsp;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>A blend moves the crossfade curve one step per bar: during bar k of L the position is (k + 1) / (L + 1), so
/// neither deck is ever fully off inside the window. A cut swaps on the line.</summary>
public sealed class TransitionLanes(ICrossfadeCurve curve) : ITransitionLanes
{
    private readonly ICrossfadeCurve _curve = curve;

    public TransitionMix Mix(TransitionShape shape, int lengthBars, double barsIn)
    {
        if (barsIn < 0) return new TransitionMix(1, 0);
        if (shape == TransitionShape.Cut || barsIn >= lengthBars) return new TransitionMix(0, 1);
        double position = (Math.Floor(barsIn) + 1) / (lengthBars + 1);
        _curve.ComputeGains(position, out float gainOut, out float gainIn);
        return new TransitionMix(gainOut, gainIn);
    }
}
