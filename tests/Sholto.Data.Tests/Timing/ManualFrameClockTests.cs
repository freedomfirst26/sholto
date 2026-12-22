using Sholto.Data.Timing;

namespace Sholto.Data.Tests.Timing;

public sealed class ManualFrameClockTests
{
    private readonly DateTime _start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Now_WithStart_ReportsStartUntilAdvanced()
    {
        var clock = new ManualFrameClock(_start);

        Assert.Equal(_start, clock.Now);
        Assert.Equal(_start, clock.Now);
    }

    [Fact]
    public void Advance_WithStart_MovesNowByExactlySpan()
    {
        var clock = new ManualFrameClock(_start);
        var span = TimeSpan.FromTicks(160_001);

        clock.Advance(span);
        clock.Advance(span);

        Assert.Equal(_start + span + span, clock.Now);
    }

    [Fact]
    public void Tick_WithStart_DispatchesTheAdvancedNow()
    {
        var clock = new ManualFrameClock(_start);
        DateTime? seen = null;
        clock.Subscribe(new LambdaFrameHandler(now => seen = now), 0);

        clock.Advance(TimeSpan.FromMilliseconds(16));
        clock.Tick();

        Assert.Equal(_start + TimeSpan.FromMilliseconds(16), seen);
    }

    [Fact]
    public void Now_WithoutStart_ReportsWallTime()
    {
        var clock = new ManualFrameClock();

        var before = DateTime.UtcNow;
        var now = clock.Now;
        var after = DateTime.UtcNow;

        Assert.InRange(now, before, after);
    }

    [Fact]
    public void Advance_WithoutStart_Throws()
    {
        var clock = new ManualFrameClock();

        Assert.Throws<InvalidOperationException>(() => clock.Advance(TimeSpan.FromMilliseconds(16)));
    }

    [Fact]
    public void An_unsubscribed_handler_is_not_ticked_and_the_others_still_are()
    {
        var clock = new ManualFrameClock();
        var ticked = new List<string>();
        var leaving = new LambdaFrameHandler(_ => ticked.Add("leaving"));
        clock.Subscribe(leaving, 0);
        clock.Subscribe(new LambdaFrameHandler(_ => ticked.Add("staying")), 1);

        clock.Unsubscribe(leaving);
        clock.Tick();

        Assert.Equal(["staying"], ticked);
    }
}
