using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>Where the worked example's joins fall on a strip 742 wide.</summary>
public class SetSongStripWindowsTests
{
    private const double Width = 742;
    private readonly WorkedExampleSong _example = new();
    private readonly MinimapGeometry _geometry = new();

    [Theory]
    [InlineData(0, 0, 64.52)]
    [InlineData(16, 64.52, 129.04)]
    public void The_two_windows_and_the_played_part_sit_on_their_bars(int enterBar, double inLeft, double inRight)
    {
        var windows = new SetSongStripWindows(_example.Create(), _example.Join(enterBar), _example.Join(0), Width, _geometry);

        Assert.Equal(inLeft, windows.In!.Value.Left, 2);
        Assert.Equal(inRight, windows.In.Value.Right, 2);
        Assert.Equal(612.96, windows.Out!.Value.Left, 2);     // bar 152 of 184
        Assert.Equal(677.48, windows.Out.Value.Right, 2);     // bar 168
        Assert.Equal(inLeft, windows.PlayedFrom, 2);
        Assert.Equal(677.48, windows.PlayedTo, 2);
    }

    [Fact]
    public void Bars_are_counted_from_the_first_downbeat()
    {
        var song = _example.Create() with { FirstDownbeatSec = 1.92, DurationSec = 185 * 1.92 };

        var windows = new SetSongStripWindows(song, _example.Join(0), null, Width, _geometry);

        Assert.Equal(Width / 185, windows.In!.Value.Left, 2);
    }

    [Fact]
    public void A_side_with_no_plan_is_played_to_the_edge()
    {
        var unplanned = new SetJoin(Guid.NewGuid(), Guid.NewGuid(), JoinState.Unplanned);

        var windows = new SetSongStripWindows(_example.Create(), null, unplanned, Width, _geometry);

        Assert.Null(windows.In);
        Assert.Null(windows.Out);
        Assert.Equal((0, Width), (windows.PlayedFrom, windows.PlayedTo));
    }

    [Fact]
    public void A_window_past_the_end_stops_at_the_edge()
    {
        var late = _example.Join(0) with { FromBar = 180 };

        var windows = new SetSongStripWindows(_example.Create(), null, late, Width, _geometry);

        Assert.Equal(Width, windows.Out!.Value.Right);
    }
}
