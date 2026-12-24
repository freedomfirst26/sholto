using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Tests.ViewModels;
using Sholto.Interface.MainUI.ViewModels.CuePane;
using Sholto.Interface.MainUI.ViewModels.Memory;

namespace Sholto.Interface.MainUI.Tests.CuePaneViews;

/// <summary>The slide-out's hot-cue rows as the DJ meets them, driven by real pointer input: the bar number jumps, the
/// rest of the row edits, and everything lines up with the memory side.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class HotSideTests
{
    private const string LongName = "A very long name for the breakdown that cannot fit";

    private readonly MemoryPoint[] _points = [new(1, 4, null, CueColour.Red, "Vocals in", false), new(2, 8, 12, CueColour.Aqua, LongName, true)];

    private CuePaneRig Open(int cues = 2)
    {
        var rig = new CuePaneRig(cues, memory: _points);
        rig.Vm.Toggle();
        rig.Settle();
        return rig;
    }

    private Button HotRow(CuePaneRig rig, int pad) => rig.View.GetVisualDescendants().OfType<Button>()
        .First(b => b.Classes.Contains("row") && b.DataContext is CuePadViewModel row && row.Index == pad);

    private Button MemoryRow(CuePaneRig rig, int id) => rig.View.GetVisualDescendants().OfType<Button>()
        .First(b => b.Classes.Contains("row") && b.DataContext is MemoryRowViewModel row && row.Id == id);

    private Button Part(Button row, string part) => row.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains(part));

    private TextBlock Text(Button row, string text) => row.GetVisualDescendants().OfType<TextBlock>().First(t => t.IsVisible && t.Text == text);

    private double Left(CuePaneRig rig, Visual of) => of.TranslatePoint(new Point(0, 0), rig.Window)!.Value.X;

    private double Right(CuePaneRig rig, Visual of) => of.TranslatePoint(new Point(of.Bounds.Width, 0), rig.Window)!.Value.X;

    private F9RecordingCommandHandler<T> Record<T>(CuePaneRig rig) where T : struct, ICommand
    {
        var handler = new F9RecordingCommandHandler<T>();
        rig.Bus.Register(handler);
        return handler;
    }

    [Theory]
    [InlineData(PlayPhase.Stopped)]
    [InlineData(PlayPhase.Playing)]
    public void A_click_on_the_bar_number_jumps_there_and_the_list_stays_open(PlayPhase phase)
    {
        var rig = Open();
        var seeks = Record<SeekDeck>(rig);
        var presses = Record<PressHotCue>(rig);
        try
        {
            rig.Bus.Publish(new DeckPlayStateChanged(0, phase, false));
            var plate = Part(HotRow(rig, 1), "goto");
            var corner = plate.TranslatePoint(new Point(2, 1), rig.Window)!.Value;
            rig.Click(corner.X, corner.Y);   // its whole height is the target

            var seek = Assert.Single(seeks.Received);
            Assert.Equal(0, seek.Deck);
            Assert.Equal(10.0, seek.Seconds);
            Assert.Empty(presses.Received);
            Assert.True(rig.Vm.IsOpen);
            Assert.All(rig.Vm.Card.Pads, pad => Assert.False(pad.IsEditing));
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void A_click_on_the_rest_of_the_row_edits_and_jumps_nowhere()
    {
        var rig = Open();
        var seeks = Record<SeekDeck>(rig);
        try
        {
            rig.Click(Text(HotRow(rig, 1), "Cue 2"));
            Assert.True(rig.Vm.Card.Pads[1].IsEditing);
            Assert.Empty(seeks.Received);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void An_empty_row_has_no_bar_number_and_still_sets_a_cue_wherever_it_is_clicked()
    {
        var rig = Open();
        var sets = Record<SetHotCueAtPlayhead>(rig);
        try
        {
            var row = HotRow(rig, 5);
            Assert.False(Part(row, "goto").IsVisible);
            var at = row.TranslatePoint(new Point(50, 12), rig.Window)!.Value;   // where a set row has its bar number
            rig.Click(at.X, at.Y);
            Assert.Equal(5, Assert.Single(sets.Received).Pad);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_bar_number_says_jump_here_shows_bar_and_beat_and_follows_the_grid()
    {
        var rig = Open();
        try
        {
            var plate = Part(HotRow(rig, 1), "goto");
            Assert.Equal("Jump here", ToolTip.GetTip(plate));
            Assert.Equal("6.1", ((TextBlock)plate.Content!).Text);
            rig.SetGrid(1, 2.0);
            rig.Settle();
            Assert.Equal("5.3", ((TextBlock)plate.Content!).Text);
            rig.SetGrid(0, 0);
            rig.Settle();
            Assert.Equal("0:10", ((TextBlock)plate.Content!).Text);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Both_sides_line_up_and_pointing_at_a_row_moves_nothing()
    {
        var rig = Open();
        try
        {
            rig.SetHotCues(new HotCue(0, 4, CueColour.Pink, "Drop"), new HotCue(1, 8, CueColour.Blue, LongName));
            var hot = HotRow(rig, 1);
            var plate = Part(hot, "goto");
            var name = Text(hot, LongName);
            var places = new[] { Left(rig, plate), Right(rig, plate), Left(rig, name), Right(rig, name), Right(rig, Part(hot, "plate")) };
            Assert.Equal(places[2], Left(rig, Text(HotRow(rig, 0), "Drop")));
            Assert.Equal(places[2], Left(rig, Text(HotRow(rig, 5), "+")));

            var over = name.TranslatePoint(new Point(20, 8), rig.Window)!.Value;
            rig.Move(over.X, over.Y);
            var cross = Part(hot, "padx");
            Assert.True(cross.IsVisible);
            Assert.Equal(places, new[] { Left(rig, plate), Right(rig, plate), Left(rig, name), Right(rig, name), Right(rig, Part(hot, "plate")) });
            var crossAt = Left(rig, cross);
            Assert.Equal("Delete", ToolTip.GetTip(cross));

            rig.Vm.ShowMemory();
            rig.Settle();
            var memory = MemoryRow(rig, 1);
            var memoryName = Text(memory, "Vocals in");
            rig.Move(over.X, memoryName.TranslatePoint(new Point(0, 8), rig.Window)!.Value.Y);
            Assert.Equal(places[..3], new[] { Left(rig, Part(memory, "goto")), Right(rig, Part(memory, "goto")), Left(rig, memoryName) });
            Assert.True(Part(memory, "padx").IsVisible);
            Assert.Equal(crossAt, Left(rig, Part(memory, "padx")));
            Assert.Equal("Delete", ToolTip.GetTip(Part(memory, "padx")));
            Assert.Equal(places[4], Right(rig, Part(MemoryRow(rig, 2), "star")));
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_rows_are_saved_as_pictures()
    {
        var rig = Open(8);
        try
        {
            rig.SetHotCues([.. Enumerable.Range(0, 8).Select(i => new HotCue(i, 16.5 * i, (CueColour)i,
                i switch { 1 => null, 4 => LongName, _ => $"Cue {i + 1}" }, i % 3 == 2 ? HotCueTriggerMode.Hold : HotCueTriggerMode.Play))]);
            rig.Save("hot-side-8.png");
            var over = Text(HotRow(rig, 4), LongName).TranslatePoint(new Point(20, 8), rig.Window)!.Value;
            rig.Move(over.X, over.Y);
            rig.Save("hot-side-8-hover.png");
            var plate = Part(HotRow(rig, 0), "goto").TranslatePoint(new Point(10, 10), rig.Window)!.Value;
            rig.Move(plate.X, plate.Y);
            rig.Save("hot-side-8-jump.png");
        }
        finally { rig.Close(); }
    }
}
