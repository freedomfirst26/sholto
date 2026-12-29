using Sholto.Data.Messaging;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.PhraseTransitions;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The countdown chip follows <see cref="TransitionChanged"/>: a clock and the bars to IN while queued,
/// the mixing picture and the bars to OUT past the line, beat cells in the last bar of each, the refused picture with its reason in words, hidden
/// otherwise.</summary>
public class TransitionChipViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());

    [Fact]
    public void Starts_hidden()
    {
        var chip = Chip();
        Assert.False(chip.IsVisible);
        Assert.Equal(TransitionChipGlyph.None, chip.Glyph);
    }

    [Theory]
    [InlineData(TransitionStage.Armed)]
    [InlineData(TransitionStage.PreRoll)]
    public void Armed_shows_clock_and_bars(TransitionStage stage)
    {
        var chip = Chip();
        _bus.Publish(Changed(stage, barsToGo: 8));

        Assert.True(chip.IsVisible);
        Assert.Equal(TransitionChipGlyph.Clock, chip.Glyph);
        Assert.True(chip.IsClock);
        Assert.Equal(8, chip.BarsToGo);
        Assert.Equal("8", chip.Digit);
        Assert.Equal("IN", chip.Marker);
        Assert.Contains("8 bars", chip.ToolTip);
    }

    [Fact]
    public void Last_bar_shows_beat_cells()
    {
        var chip = Chip();
        _bus.Publish(Changed(TransitionStage.PreRoll, barsToGo: 1, beatsToGo: 3));

        Assert.Equal(TransitionChipGlyph.BeatCells, chip.Glyph);
        Assert.True(chip.IsBeatCells);
        Assert.Equal(3, chip.BeatsToGo);
        Assert.Equal("1", chip.Digit);
        Assert.Equal([true, true, true, false], chip.BeatCells);
    }

    [Fact]
    public void Running_counts_the_bars_to_OUT()
    {
        var chip = Chip();
        _bus.Publish(Changed(TransitionStage.Running, barsToGo: 12));

        Assert.True(chip.IsVisible);
        Assert.Equal(TransitionChipGlyph.Mix, chip.Glyph);
        Assert.True(chip.IsMix);
        Assert.Equal("OUT", chip.Marker);
        Assert.Equal("12", chip.Digit);
        Assert.Contains("12 bars to the OUT marker", chip.ToolTip);
    }

    [Fact]
    public void The_last_bar_before_OUT_shows_beat_cells_too()
    {
        var chip = Chip();
        _bus.Publish(Changed(TransitionStage.Running, barsToGo: 1, beatsToGo: 2));

        Assert.True(chip.IsBeatCells);
        Assert.False(chip.IsDimmed);
        Assert.Equal("OUT", chip.Marker);
        Assert.Equal([true, true, false, false], chip.BeatCells);
        Assert.Contains("OUT marker", chip.ToolTip);
    }

    [Fact]
    public void Refused_names_the_reason_in_the_tooltip()
    {
        var chip = Chip();
        _bus.Publish(Changed(TransitionStage.Refused, why: TransitionRefusal.OtherNotPlaying));

        Assert.True(chip.IsVisible);
        Assert.Equal(TransitionChipGlyph.Refused, chip.Glyph);
        Assert.Contains("other deck", chip.ToolTip);
        Assert.Contains("playing", chip.ToolTip);
    }

    [Theory]
    [InlineData(TransitionStage.Idle)]
    [InlineData(TransitionStage.Done)]
    [InlineData(TransitionStage.Cancelled)]
    public void Idle_done_and_cancelled_hide(TransitionStage stage)
    {
        var chip = Chip();
        _bus.Publish(Changed(TransitionStage.Armed, barsToGo: 4));
        _bus.Publish(Changed(stage));

        Assert.False(chip.IsVisible);
        Assert.Equal(TransitionChipGlyph.None, chip.Glyph);
        Assert.Equal(string.Empty, chip.ToolTip);
    }

    [Fact]
    public void Flash_follows_the_event_and_notifies()
    {
        var chip = Chip();
        var changed = new List<string?>();
        chip.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _bus.Publish(Changed(TransitionStage.Armed, barsToGo: 4, flashOn: true));

        Assert.True(chip.FlashOn);
        Assert.Contains(nameof(TransitionChipViewModel.FlashOn), changed);
        Assert.Contains(nameof(TransitionChipViewModel.Glyph), changed);
    }

    [Theory]
    [InlineData(TransitionStage.Armed, 4, false, true)]
    [InlineData(TransitionStage.Armed, 4, true, false)]
    [InlineData(TransitionStage.PreRoll, 1, false, true)]
    [InlineData(TransitionStage.Running, 3, false, false)]
    [InlineData(TransitionStage.Refused, 0, false, false)]
    public void Only_the_countdown_dims_on_the_blink(TransitionStage stage, int bars, bool flashOn, bool dimmed)
    {
        var chip = Chip();
        _bus.Publish(Changed(stage, barsToGo: bars, flashOn: flashOn));
        Assert.Equal(dimmed, chip.IsDimmed);
    }

    [Fact]
    public void A_late_chip_picks_up_the_queued_state()
    {
        _bus.Publish(Changed(TransitionStage.Armed, barsToGo: 6));
        Assert.Equal(TransitionChipGlyph.Clock, Chip().Glyph);
    }

    [Theory]
    [InlineData(TransitionStage.Armed)]
    [InlineData(TransitionStage.PreRoll)]
    public void Pencil_shows_while_editable(TransitionStage stage)
    {
        var chip = Chip();
        Assert.False(chip.CanEdit);
        _bus.Publish(Settings());
        Assert.False(chip.CanEdit);   // nothing queued

        _bus.Publish(Changed(stage, barsToGo: 2));

        Assert.True(chip.CanEdit);
    }

    [Fact]
    public void Pencil_hides_while_mixing()
    {
        var chip = Chip();
        _bus.Publish(Settings(editable: false));
        _bus.Publish(Changed(TransitionStage.Running, barsToGo: 8));

        Assert.False(chip.CanEdit);
    }

    [Fact]
    public void Edit_raises_EditRequested()
    {
        var chip = Chip();
        var raised = 0;
        chip.EditRequested += () => raised++;
        chip.Edit();
        Assert.Equal(0, raised);
        _bus.Publish(Settings());
        _bus.Publish(Changed(TransitionStage.Armed, barsToGo: 4));

        chip.Edit();

        Assert.Equal(1, raised);
    }

    private TransitionSettingsChanged Settings(bool editable = true) => new(default, default, editable);

    private TransitionChipViewModel Chip() => new TransitionChipViewModelFactory(_bus).Create();

    private TransitionChanged Changed(TransitionStage stage, int barsToGo = 0, int beatsToGo = 0, bool flashOn = false,
        TransitionRefusal why = TransitionRefusal.None)
    {
        var idle = stage == TransitionStage.Idle;
        return new TransitionChanged(stage, idle ? -1 : 0, idle ? -1 : 1, 16, 32, 0, barsToGo, beatsToGo, flashOn, why);
    }
}
