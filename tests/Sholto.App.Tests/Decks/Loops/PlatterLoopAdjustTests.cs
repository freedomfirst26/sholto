using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.App.Tests.Performance;
using Sholto.Data.Appearance;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Decks.Loops;

/// <summary>While a deck is in loop IN / OUT ADJUST the jog moves the loop edge only: no silent seek, no
/// scratch, and a touch does not grab.</summary>
public class PlatterLoopAdjustTests
{
    private static readonly Origin Jog = new(InterfaceIds.Controller, "deck.jog", "jog.turn");

    private static (PerformanceRig Rig, Platter Platter, AdjustingLoopControl Loop) Build(bool adjusting)
    {
        var rig = new PerformanceRig();
        var loop = new AdjustingLoopControl(adjusting);
        var platter = new Platter(rig.Core.Decks, rig.Scratch, rig.Seek, rig.Recency, Options.Create(new ScratchOptions()), loop);
        return (rig, platter, loop);
    }

    [Fact]
    public void PlatterTurnWhileAdjusting_DoesNotSeekOrScratch()
    {
        var (rig, platter, loop) = Build(adjusting: true);

        platter.Handle(new TurnPlatter(0, 5, PlatterSurface.SideRing, false, Jog));
        platter.Handle(new TurnPlatter(0, -3, PlatterSurface.Top, false, Jog));
        platter.Handle(new TurnPlatter(0, 2, PlatterSurface.Top, true, Jog));

        Assert.Equal([5, -3, 2], loop.Ticks);
        Assert.Equal(0.0, rig.Seek.PendingSeconds(0));
        Assert.Equal(0.0, rig.Scratch.StateOf(0).TickAccum);
        Assert.Equal(DateTime.MinValue, rig.Recency.LastJogAt);
    }

    [Fact]
    public void PlatterTouchWhileAdjusting_DoesNotGrab()
    {
        var (rig, platter, _) = Build(adjusting: true);

        platter.Handle(new TouchPlatter(0, true, false, Jog));

        Assert.False(rig.Scratch.StateOf(0).Touching);
    }

    [Fact]
    public void PlatterTurnWhenNotAdjusting_SeeksAsBefore()
    {
        var (rig, platter, loop) = Build(adjusting: false);

        platter.Handle(new TurnPlatter(0, 5, PlatterSurface.SideRing, false, Jog));

        Assert.Equal([5], loop.Ticks);
        Assert.NotEqual(0.0, rig.Seek.PendingSeconds(0));
    }
}
