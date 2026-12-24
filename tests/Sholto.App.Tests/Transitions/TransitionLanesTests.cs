using Sholto.App.Dsp;
using Sholto.App.Transitions;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

public class TransitionLanesTests
{
    private const int Bars = 8;

    private readonly EqualPowerCrossfade _curve = new();
    private readonly TransitionLanes _lanes;

    public TransitionLanesTests() => _lanes = new TransitionLanes(_curve);

    private TransitionMix Blend(double barsIn) => _lanes.Mix(TransitionShape.Blend, Bars, barsIn);

    private TransitionMix CurveAt(double position)
    {
        _curve.ComputeGains(position, out float a, out float b);
        return new TransitionMix(a, b);
    }

    [Fact]
    public void Blend_steps_once_per_bar()
    {
        Assert.Equal(Blend(0.0), Blend(0.99));
        Assert.NotEqual(Blend(0.0), Blend(1.0));
    }

    [Fact]
    public void Blend_first_step_is_one_ninth() => Assert.Equal(CurveAt(1.0 / 9), Blend(0.5));

    [Fact]
    public void Blend_last_step_is_eight_ninths() => Assert.Equal(CurveAt(8.0 / 9), Blend(7.5));

    [Fact]
    public void Before_the_line_out_is_full()
    {
        Assert.Equal(new TransitionMix(1, 0), Blend(-0.01));
        Assert.Equal(new TransitionMix(1, 0), _lanes.Mix(TransitionShape.Cut, 0, -0.01));
    }

    [Fact]
    public void After_the_end_in_is_full() => Assert.Equal(new TransitionMix(0, 1), Blend(8));

    [Fact]
    public void Cut_swaps_on_the_line() => Assert.Equal(new TransitionMix(0, 1), _lanes.Mix(TransitionShape.Cut, 0, 0));
}
