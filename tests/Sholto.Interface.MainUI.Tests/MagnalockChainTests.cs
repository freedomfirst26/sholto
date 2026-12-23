using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Sholto.Data.Decks;
using Sholto.Data.Library;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The chain between the decks in the real main window: always there to click, and what it draws for each
/// Magnalock and link state.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class MagnalockChainTests
{
    private const string OnTip = "Magnalock on. Click to turn off";
    private const string OffTip = "Magnalock off. Click to turn on";

    private static async Task WithWindow(Action<TrackListDragRig, Button> test)
    {
        var rig = await TrackListDragRig.CreateAsync();
        rig.Window.Show();
        Dispatcher.UIThread.RunJobs();
        try { test(rig, rig.Window.FindControl<Button>("MagnalockButton")!); }
        finally { rig.Window.Close(); }
    }

    private static void Publish(TrackListDragRig rig, bool on, MagnetLink link)
    {
        rig.Library.Bus.Publish(new MagnalockChanged(on));
        rig.Library.Bus.Publish(new MagnetLinkChanged(link));
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public Task A_click_anywhere_in_its_28_px_sends_the_command() => WithWindow((rig, chain) =>
    {
        var sent = new F9RecordingCommandHandler<ToggleMagnalock>();
        rig.Library.Bus.Register<ToggleMagnalock>(sent);
        Assert.True(chain.IsEffectivelyVisible);
        Assert.True(chain.Bounds.Width >= 28 && chain.Bounds.Height >= 28, $"{chain.Bounds}");
        Assert.NotNull(chain.Cursor);
        Assert.False(chain.Focusable);

        // The corners of the hit area, with neither deck playing (the meter beside it is hidden).
        foreach (var at in new[] { new Point(1, 1), new Point(27, 27) })
        {
            int before = sent.Received.Count;
            var p = chain.TranslatePoint(at, rig.Window)!.Value;
            rig.Window.MouseMove(p);
            rig.Window.MouseDown(p, MouseButton.Left);
            rig.Window.MouseUp(p, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(before + 1, sent.Received.Count);
        }
    });

    [Theory]
    [InlineData(true, MagnetLink.Off, "MagnalockOpen")]
    [InlineData(true, MagnetLink.Eligible, "MagnalockOpen")]
    [InlineData(true, MagnetLink.Locked, "MagnalockClosed")]
    [InlineData(false, MagnetLink.Off, "MagnalockOff")]
    [InlineData(false, MagnetLink.Locked, "MagnalockOff")]
    public Task One_chain_is_drawn_for_each_state(bool on, MagnetLink link, string shown) => WithWindow((rig, chain) =>
    {
        Publish(rig, on, link);

        foreach (var name in new[] { "MagnalockOpen", "MagnalockClosed", "MagnalockOff" })
            Assert.Equal(name == shown, rig.Window.FindControl<Control>(name)!.IsEffectivelyVisible);
        Assert.Equal(on ? OnTip : OffTip, ToolTip.GetTip(chain));
        Assert.Equal(on && link == MagnetLink.Off, chain.Classes.Contains("faint"));
    });

    [Fact]
    public Task The_icon_stays_where_it_was() => WithWindow((rig, _) =>
    {
        // 22 px wide, 14 px left of the 360 px meter centred in the window, as before it could be clicked.
        Publish(rig, false, MagnetLink.Off);
        var icon = rig.Window.FindControl<Control>("MagnalockOff")!;
        var right = icon.TranslatePoint(new Point(icon.Bounds.Width, 0), rig.Window)!.Value.X;

        Assert.Equal(22, icon.Bounds.Width);
        Assert.Equal((rig.Window.ClientSize.Width - 360) / 2 - 14, right, 1.0);
    });
}
