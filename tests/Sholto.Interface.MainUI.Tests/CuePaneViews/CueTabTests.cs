using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tests.Tutorial;
using CuePaneView = Sholto.Interface.MainUI.Views.CuePane;

namespace Sholto.Interface.MainUI.Tests.CuePaneViews;

/// <summary>The hot-cue tab as the DJ meets it, driven by real pointer input: the closed tab is the edge of the list,
/// hovering brings out the numbered flags, a click slides the list out and the nub puts it back.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class CueTabTests
{
    // Points in the window, x from the deck's right edge: the closed nub, the closed strip near the top, beside the nub.
    private const double Edge = CuePaneRig.Width, Middle = CuePaneRig.Height / 2, OpenCard = 248;

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(8)]
    public void Closed_it_shows_a_sliver_per_slot_and_the_count(int cues)
    {
        var rig = new CuePaneRig(cues);
        try
        {
            Assert.Equal(cues > 0, rig.OpenedOnLoad);
            Assert.Equal(10, rig.CardShown);
            Assert.Equal(cues.ToString(), rig.Count);
            Assert.Equal(8, rig.Flags.Count);
            for (var i = 0; i < 8; i++)
            {
                var flag = rig.Flags[i];
                var fill = flag.Children.OfType<CueColourFill>().Single();
                Assert.Equal(i < cues, fill.IsVisible);
                Assert.Equal(i >= cues, flag.Children.OfType<Border>().Single().IsVisible);
                if (i < cues) Assert.Equal((CueColour)i, fill.Colour);
                Assert.Equal(7, rig.Face(flag).Width);
                Assert.Equal(3, rig.Face(flag).X - (Edge - 10));
                Assert.All(flag.Children.OfType<TextBlock>(), number => Assert.Equal(0, number.Opacity));
            }
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_slivers_are_drawn_whole_in_the_cues_colours()
    {
        var rig = new CuePaneRig(8);
        try
        {
            foreach (var flag in rig.Flags)
            {
                var fill = flag.Children.OfType<CueColourFill>().Single();
                var colour = fill.Palette!.Cues[(int)fill.Colour];
                var face = rig.Face(flag);
                Assert.Equal(colour, rig.PixelAt(face.X + 1, face.Center.Y));   // nothing clips its left side
                Assert.Equal(colour, rig.PixelAt(face.Right - 2, face.Center.Y));
            }
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_slivers_sit_at_the_heights_of_the_lists_rows_and_all_eight_fit_the_deck()
    {
        var rig = new CuePaneRig(2);
        try
        {
            var closed = rig.Flags.Select(f => (rig.Face(f).Y, rig.Face(f).Height)).ToList();
            rig.Vm.Toggle();
            rig.Settle();
            Assert.Equal(closed, rig.Flags.Select(f => (rig.Face(f).Y, rig.Face(f).Height)));
            Assert.InRange(rig.Card.Bounds.Top, 0, CuePaneRig.Height);
            Assert.InRange(rig.Card.Bounds.Height, 217, CuePaneRig.Height);   // the switch, 8 rows, padding and border, nothing cut
            Assert.InRange(rig.Face(rig.Flags[7]).Bottom, 0, CuePaneRig.Height - 3);
        }
        finally { rig.Close(); }
    }

    [Theory]
    [InlineData(20, Middle)]   // the nub
    [InlineData(4, 15)]        // the strip, near the top
    public void Hovering_brings_out_the_numbered_flags_without_opening(double fromEdge, double y)
    {
        var rig = new CuePaneRig(2);
        try
        {
            rig.Move(Edge - fromEdge, y);
            Assert.False(rig.Vm.IsOpen);
            Assert.Equal(33, rig.CardShown);
            Assert.All(rig.Flags, flag =>
            {
                Assert.Equal(20, rig.Face(flag).Width);
                Assert.True(rig.Face(flag).Right < Edge);
                Assert.All(flag.Children.OfType<TextBlock>(), number => Assert.Equal(1, number.Opacity));
            });

            rig.Move(100, 100);
            Assert.False(rig.Vm.IsOpen);
            Assert.Equal(10, rig.CardShown);
            Assert.Equal(7, rig.Face(rig.Flags[0]).Width);
        }
        finally { rig.Close(); }
    }

    [Theory]
    [InlineData(20, Middle)]
    [InlineData(4, 15)]
    public void A_click_on_the_tab_opens_the_list_and_the_nub_closes_it(double fromEdge, double y)
    {
        var rig = new CuePaneRig(2);
        try
        {
            rig.Click(Edge - fromEdge, y);
            Assert.True(rig.Vm.IsOpen);
            Assert.Equal(OpenCard, rig.CardShown);
            Assert.Equal("2", rig.Count);

            rig.Click(Edge - OpenCard - 9, Middle);
            Assert.False(rig.Vm.IsOpen);
            Assert.Equal(10, rig.CardShown);
            Assert.Equal(0, rig.WaveformPresses);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void A_click_away_closes_the_open_list()
    {
        var rig = new CuePaneRig(2);
        try
        {
            rig.Vm.Toggle();
            rig.Settle();
            rig.Click(100, 100);
            Assert.False(rig.Vm.IsOpen);
            Assert.Equal(10, rig.CardShown);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Esc_in_the_main_window_closes_both_decks_lists()
    {
        var rig = new TourWindowRig();
        try
        {
            foreach (var pane in new[] { rig.Vm.CuePane1!, rig.Vm.CuePane2! })
            {
                ((IEventHandler<DeckContentChanged>)pane.Card).Handle(new DeckContentChanged(pane.Card.Deck,
                    new DeckTrack("/a.mp3", "T", "A", TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true, null));
                ((IEventHandler<DeckHotCuesChanged>)pane.Card).Handle(new DeckHotCuesChanged(pane.Card.Deck, [new HotCue(0, 1, CueColour.Red)]));
                Assert.True(pane.IsOpen);
            }
            rig.Settle();
            rig.Press(Key.Escape);
            Assert.False(rig.Vm.CuePane1!.IsOpen);
            Assert.False(rig.Vm.CuePane2!.IsOpen);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void In_the_main_window_nothing_covers_either_decks_tab()
    {
        var rig = new TourWindowRig();
        try
        {
            foreach (var pane in new[] { rig.Vm.CuePane1!, rig.Vm.CuePane2! })
                ((IEventHandler<DeckContentChanged>)pane.Card).Handle(new DeckContentChanged(pane.Card.Deck,
                    new DeckTrack("/a.mp3", "T", "A", TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true, null));
            rig.Settle();
            foreach (var view in rig.Window.GetVisualDescendants().OfType<CuePaneView>())
            {
                var tab = view.FindControl<Button>("Tab")!;
                var at = tab.TranslatePoint(new Point(9, tab.Bounds.Height / 2), rig.Window)!.Value;
                rig.Window.MouseMove(at);
                rig.Settle();
                Assert.True(tab.IsPointerOver, $"covered by {rig.Window.InputHitTest(at)}");
                rig.Window.MouseDown(at, MouseButton.Left);
                rig.Window.MouseUp(at, MouseButton.Left);
                rig.Settle();
                Assert.True(((Sholto.Interface.MainUI.ViewModels.CuePane.CuePaneViewModel)view.DataContext!).IsOpen);
            }
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Outside_the_tab_the_waveform_keeps_its_presses()
    {
        var rig = new CuePaneRig(2);
        try
        {
            rig.Click(Edge - 40, Middle);   // left of the nub
            rig.Click(Edge - 20, 40);       // above the nub, beside the strip
            rig.Click(Edge - 20, 180);      // below it
            Assert.Equal(3, rig.WaveformPresses);
            Assert.False(rig.Vm.IsOpen);

            rig.Move(Edge - 4, 15);         // hovered, the tab is wider, but no wider than what shows
            rig.Click(Edge - 40, 40);
            Assert.Equal(4, rig.WaveformPresses);
            Assert.False(rig.Vm.IsOpen);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Open_a_click_on_a_flag_reaches_its_row_not_the_tab()
    {
        var rig = new CuePaneRig(2);
        try
        {
            rig.Vm.Toggle();
            rig.Settle();
            var flag = rig.Face(rig.Flags[1]).Center;
            rig.Click(flag.X, flag.Y);
            Assert.True(rig.Vm.IsOpen);
            Assert.True(rig.Vm.Card.Pads[1].IsEditing);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Keyboard_focus_shows_the_hover_state()
    {
        var rig = new CuePaneRig(2);
        try
        {
            rig.Tab.Focus(NavigationMethod.Tab);
            rig.Settle();
            Assert.False(rig.Vm.IsOpen);
            Assert.Equal(33, rig.CardShown);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Hovering_paints_the_nub_in_the_primary_colour()
    {
        var rig = new CuePaneRig(2);
        try
        {
            var nub = rig.Tab.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Nub");
            Assert.Same(rig.Window.FindResource("SholtoAccent"), nub.Background);
            Assert.Equal((18, 42), (nub.Bounds.Width, nub.Bounds.Height));
            rig.Move(Edge - 20, Middle);
            Assert.Same(rig.Window.FindResource("SholtoPrimary"), nub.Background);
            Assert.Same(rig.Window.FindResource("SholtoOnPrimary"), rig.Tab.Foreground);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void With_motion_it_slides_there_and_then_nothing_moves()
    {
        var rig = new CuePaneRig(2, reducedMotion: false, new CuePaneOptions { SlideMs = 200, CloseMs = 200, HoverMs = 100 });
        try
        {
            WaitUntil(rig, () => rig.CardShown == 10);
            var places = new List<double>();
            rig.View.PropertyChanged += (_, e) => { if (e.Property == CuePaneView.SlideOffsetProperty) places.Add(rig.View.SlideOffset); };

            rig.Vm.Toggle();
            Assert.True(rig.CardShown < OpenCard, "it jumped");
            WaitUntil(rig, () => rig.CardShown == OpenCard && rig.View.FlagGrowth == 1);
            Assert.Contains(places, x => x is > 0 and < 238);

            places.Clear();
            rig.Settle();
            Assert.Empty(places);
            Assert.True(rig.View.IsArrangeValid && rig.Flags.All(f => f.IsArrangeValid));

            rig.Vm.Close();
            WaitUntil(rig, () => rig.CardShown == 10 && rig.View.FlagGrowth == 0);
            // Turning back half-way carries on from there: nothing on the way is past where it was.
            rig.Vm.Toggle();
            WaitUntil(rig, () => rig.CardShown > 60);
            places.Clear();
            var turned = rig.View.SlideOffset;
            rig.Vm.Close();
            Assert.Equal(turned, rig.View.SlideOffset, 3);
            WaitUntil(rig, () => rig.CardShown == 10);
        }
        finally { rig.Close(); }
    }

    private void WaitUntil(CuePaneRig rig, Func<bool> there)
    {
        var watch = Stopwatch.StartNew();
        while (!there())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"still at {rig.CardShown}");
            Thread.Sleep(5);
            rig.Settle();
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(8)]
    public void Each_state_is_saved_as_a_picture(int cues)
    {
        var rig = new CuePaneRig(cues);
        try
        {
            rig.Save($"cue-tab-{cues}-closed.png");
            rig.Move(Edge - 20, Middle);
            rig.Save($"cue-tab-{cues}-hover.png");
            rig.Click(Edge - 20, Middle);
            rig.Save($"cue-tab-{cues}-open.png");
            Assert.True(rig.Vm.IsOpen);
        }
        finally { rig.Close(); }
    }
}
