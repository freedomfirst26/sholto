using Sholto.App.Performance;
using Xunit;

namespace Sholto.App.Tests.Performance;

/// <summary>The platter's speed measured from the jog messages' own timing, independent of when a frame samples it.</summary>
public class PlatterTickWindowTests
{
    private static readonly DateTime T0 = new(2026, 12, 20, 1, 47, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Window = TimeSpan.FromMilliseconds(30);
    private static readonly TimeSpan OverdueMin = TimeSpan.FromMilliseconds(20);
    private const double OverdueIntervals = 2.0;

    private static double? Speed(PlatterTickWindow w, DateTime now) => w.TicksPerSecond(now, Window, OverdueIntervals, OverdueMin);

    [Fact]
    public void Steady_messages_read_the_same_speed_wherever_the_frame_falls()
    {
        var w = new PlatterTickWindow();
        // -5 ticks every 4 ms = -1250 ticks/s.
        for (int i = 0; i <= 40; i++) w.Add(T0.AddMilliseconds(4 * i), -5);

        for (double phase = 0; phase < 4; phase += 0.5)
            Assert.Equal(-1250, Speed(w, T0.AddMilliseconds(160 + phase))!.Value, 6);
    }

    [Fact]
    public void Uneven_deltas_average_over_the_window()
    {
        var w = new PlatterTickWindow();
        // 1, 2, 1, 2 ... ticks every 2 ms = 750 ticks/s on average.
        for (int i = 0; i <= 60; i++) w.Add(T0.AddMilliseconds(2 * i), i % 2 == 0 ? 1 : 2);

        Assert.InRange(Speed(w, T0.AddMilliseconds(120))!.Value, 700, 800);
    }

    [Fact]
    public void A_change_of_direction_starts_afresh()
    {
        var w = new PlatterTickWindow();
        for (int i = 0; i <= 10; i++) w.Add(T0.AddMilliseconds(4 * i), 5);
        w.Add(T0.AddMilliseconds(44), -5);

        Assert.Equal(1, w.Count);
        Assert.Null(Speed(w, T0.AddMilliseconds(45)));

        w.Add(T0.AddMilliseconds(48), -5);
        Assert.Equal(-1250, Speed(w, T0.AddMilliseconds(48))!.Value, 6);
    }

    [Fact]
    public void One_message_has_no_interval_to_measure()
    {
        var w = new PlatterTickWindow();
        Assert.Null(Speed(w, T0));
        w.Add(T0, 3);
        Assert.Null(Speed(w, T0.AddMilliseconds(1)));
    }

    [Fact]
    public void Messages_delivered_in_one_burst_have_no_interval_to_measure()
    {
        var w = new PlatterTickWindow();
        for (int i = 0; i < 8; i++) w.Add(T0.AddTicks(i * 100), -5);

        Assert.Null(Speed(w, T0.AddMilliseconds(1)));
    }

    [Fact]
    public void A_burst_after_a_stall_is_measured_from_the_message_before_the_stall()
    {
        var w = new PlatterTickWindow();
        for (int i = 0; i <= 10; i++) w.Add(T0.AddMilliseconds(4 * i), -5);
        // The app thread stalls 16 ms; the four messages it held arrive together at 56 ms.
        for (int i = 0; i < 4; i++) w.Add(T0.AddMilliseconds(56).AddTicks(i * 10), -5);

        // The 30 ms window at 56 ms keeps the message at 24 ms: 8 later messages x -5 over 32 ms, the true speed.
        Assert.InRange(Speed(w, T0.AddMilliseconds(56))!.Value, -1251, -1249);
    }

    [Fact]
    public void A_hand_that_stops_reads_zero_once_the_next_message_is_overdue()
    {
        var w = new PlatterTickWindow();
        for (int i = 0; i <= 10; i++) w.Add(T0.AddMilliseconds(4 * i), -5);

        // Overdue = max(2 x 4 ms, 20 ms) after the last message at 40 ms.
        Assert.Equal(-1250, Speed(w, T0.AddMilliseconds(59))!.Value, 6);
        Assert.Equal(0, Speed(w, T0.AddMilliseconds(61)));
        Assert.Equal(0, w.Count);
    }

    [Fact]
    public void A_slow_wind_is_overdue_only_after_two_of_its_own_intervals()
    {
        var w = new PlatterTickWindow();
        for (int i = 0; i <= 5; i++) w.Add(T0.AddMilliseconds(30 * i), 1);

        Assert.Equal(1 / 0.030, Speed(w, T0.AddMilliseconds(150 + 55))!.Value, 6);
        Assert.Equal(0, Speed(w, T0.AddMilliseconds(150 + 61)));
    }

    [Fact]
    public void A_full_window_drops_its_oldest_message()
    {
        var w = new PlatterTickWindow();
        // 300 messages inside one window: the speed is still exact.
        for (int i = 0; i < 300; i++) w.Add(T0.AddTicks(i * 1000), 1);

        Assert.Equal(1 / 0.0001, Speed(w, T0.AddTicks(299 * 1000))!.Value, 3);
    }
}
