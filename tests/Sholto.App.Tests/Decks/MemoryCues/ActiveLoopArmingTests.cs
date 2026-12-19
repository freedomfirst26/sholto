namespace Sholto.App.Tests;

/// <summary>The active saved loop engages when the playhead crosses its start going forward.</summary>
public class ActiveLoopArmingTests
{
    private readonly MemoryRig _rig = new();

    private void Frame(double playheadSec)
    {
        _rig.Park(playheadSec);
        _rig.Clock.Tick();
    }

    [Fact]
    public void ActiveLoop_EngagesWhenPlayheadCrossesStart()
    {
        _rig.Seed(MemoryRig.Alpha, 10, 12, active: true);
        _rig.Load(MemoryRig.Alpha, playheadSec: 9.9);
        _rig.SetPlaying(true);
        Frame(9.95);

        Frame(10.01);

        Assert.Equal((10.0, 12.0, (double?)4), Assert.Single(_rig.Looping.Engages));
    }

    [Fact]
    public void InactiveLoop_DoesNotEngage()
    {
        _rig.Seed(MemoryRig.Alpha, 10, 12);
        _rig.Load(MemoryRig.Alpha, playheadSec: 9.9);
        _rig.SetPlaying(true);
        Frame(9.95);

        Frame(10.01);

        Assert.Empty(_rig.Looping.Engages);
    }

    [Fact]
    public void ActiveLoop_NotWhenAlreadyInsideAfterExit()
    {
        _rig.Seed(MemoryRig.Alpha, 10, 12, active: true);
        _rig.Load(MemoryRig.Alpha, playheadSec: 9.9);
        _rig.SetPlaying(true);
        Frame(9.95);
        Frame(10.01);   // engages
        _rig.Looping.ExitLoop();
        _rig.Looping.Engages.Clear();

        Frame(10.5);
        Frame(11.0);

        Assert.Empty(_rig.Looping.Engages);
    }

    [Fact]
    public void ActiveLoop_NotWhenPaused()
    {
        _rig.Seed(MemoryRig.Alpha, 10, 12, active: true);
        _rig.Load(MemoryRig.Alpha, playheadSec: 9.9);
        Frame(9.95);

        Frame(10.01);

        Assert.Empty(_rig.Looping.Engages);
    }

    [Fact]
    public void ActiveLoop_NotWhenAnotherLoopRuns()
    {
        _rig.Seed(MemoryRig.Alpha, 10, 12, active: true);
        _rig.Load(MemoryRig.Alpha, playheadSec: 9.9);
        _rig.SetPlaying(true);
        Frame(9.95);
        _rig.RunLoop(8, 16);

        Frame(10.01);

        Assert.Empty(_rig.Looping.Engages);
    }

    [Fact]
    public void A_fresh_load_at_the_loop_is_not_a_crossing()
    {
        _rig.Seed(MemoryRig.Alpha, 10, 12, active: true);
        _rig.Load(MemoryRig.Alpha, playheadSec: 10.0);
        _rig.SetPlaying(true);

        Frame(10.01);

        Assert.Empty(_rig.Looping.Engages);
    }
}
