using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Controls.Playhead;

namespace Sholto.Interface.MainUI.Tests.Controls.Playhead;

public class PlayheadExtrapolatorTests
{
    private const long Hz = 1_000_000;          // ticks per second: one tick a microsecond
    private const double Rate = 150.0;          // columns a second (the detail waveform)
    private const double Period = 0.02;          // one audio buffer
    private static long Us(double seconds) => (long)Math.Round(seconds * Hz);

    private static PlayheadExtrapolator Make() => new(0.05, 0.02, Hz);

    [Fact]
    public void PlayingCarriesTheAnchorForwardByElapsedTime()
    {
        var x = Make();
        Assert.Equal(100 + 1.5, x.At(100, Us(1), Rate, true, Us(1.01)), 6);
    }

    [Fact]
    public void PausedReturnsTheRawPosition()
    {
        var x = Make();
        Assert.Equal(100, x.At(100, Us(1), Rate, false, Us(1.04)));
    }

    [Fact]
    public void NoAnchorReturnsTheRawPosition()
    {
        Assert.Equal(100, Make().At(100, 0, Rate, true, Us(1.04)));
    }

    [Fact]
    public void CarryIsClampedWhenTheCallbacksStop()
    {
        var x = Make();
        Assert.Equal(100 + 0.05 * Rate, x.At(100, Us(1), Rate, true, Us(9)), 6);
    }

    [Fact]
    public void ClockBeforeTheAnchorDoesNotMoveTheRawPositionBackwards()
    {
        Assert.Equal(100, Make().At(100, Us(1), Rate, true, Us(0.9)), 6);
    }

    [Fact]
    public void TwentyMillisecondStepsInGiveEvenStepsOutAtSixtyHertz()
    {
        var x = Make();
        double prev = double.NaN, maxErr = 0;
        double rawStalls = 0, extrapStalls = 0;
        double prevRaw = double.NaN;
        int frames = 600;
        for (int i = 0; i < frames; i++)
        {
            double now = 1.0 + i / 60.0;
            long periods = (long)Math.Floor(now / Period);   // the callback stamps every period
            double anchorSec = periods * Period;
            double anchorPos = anchorSec * Rate;             // position as it was at that callback
            double shown = x.At(anchorPos, Us(anchorSec), Rate, true, Us(now));
            if (!double.IsNaN(prev))
            {
                maxErr = Math.Max(maxErr, Math.Abs((shown - prev) - Rate / 60.0));
                if (shown - prev < 1e-9) extrapStalls++;
                if (anchorPos - prevRaw < 1e-9) rawStalls++;
            }
            prev = shown;
            prevRaw = anchorPos;
        }
        Assert.True(maxErr < 0.1, $"max step error {maxErr} columns");
        Assert.Equal(0, extrapStalls);
        Assert.True(rawStalls > 0.1 * frames, $"the raw position stalled only {rawStalls} frames");
    }

    [Fact]
    public void ASmallStepBackIsHeld()
    {
        var x = Make();
        double a = x.At(100, Us(1), Rate, true, Us(1.019));
        // The next stamp arrives with a position a hair behind where we had got to.
        double b = x.At(102.5, Us(1.02), Rate, true, Us(1.0201));
        Assert.True(b >= a);
    }

    [Fact]
    public void ASeekBackwardsIsFollowedAtOnce()
    {
        var x = Make();
        x.At(1000, Us(1), Rate, true, Us(1.01));
        Assert.Equal(200, x.At(200, Us(1.02), Rate, true, Us(1.02)), 6);
    }

    [Fact]
    public void ALoopWrapIsFollowedAtOnce()
    {
        var x = Make();
        x.At(5000, Us(1), Rate, true, Us(1.015));
        Assert.Equal(4000 + 0.005 * Rate, x.At(4000, Us(1.01), Rate, true, Us(1.015)), 6);
    }

    [Fact]
    public void PausingResetsTheHold()
    {
        var x = Make();
        x.At(1000, Us(1), Rate, true, Us(1.03));
        x.At(900, Us(1), Rate, false, Us(1.03));
        Assert.Equal(900.5, x.At(900, Us(1.0), Rate, true, Us(1.0) + 3333), 1);
    }

    [Fact]
    public void ExtrapolationOptionsPinTheirDefaults()
    {
        var o = new PlayheadExtrapolationOptions();
        Assert.Equal(0.05, o.MaxExtrapolationSec);
        Assert.Equal(0.02, o.JumpSec);
    }
}
