using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.CuePane;

namespace Sholto.Interface.MainUI.Tests;

public class CuePaneViewModelTests
{
    private sealed class NoEvents : IEventSubscriber
    {
        public IDisposable Subscribe<T>(IEventHandler<T> handler) where T : struct, IEvent => new NoDispose();
        private sealed class NoDispose : IDisposable { public void Dispose() { } }
    }

    private sealed class RecordingSender : ICommandSender
    {
        public List<object> Sent { get; } = [];
        public void Send<T>(in T command) where T : struct, ICommand => Sent.Add(command);
    }

    private static CuePaneViewModel Pane(RecordingSender? sender = null)
    {
        sender ??= new();
        var card = new CueDeckCardViewModel(0, new NoEvents(), sender, new CueTimeText());
        return new CuePaneViewModel(card, Options.Create(new CuePaneOptions()));
    }

    [Fact]
    public void Chip_shows_only_with_a_track_and_the_panel_closes_on_eject()
    {
        var pane = Pane();
        Assert.False(pane.HasTrack);
        IEventHandler<DeckContentChanged> content = pane.Card;
        content.Handle(new DeckContentChanged(0, new DeckTrack("/a.mp3", "T", "A", TimeSpan.FromMinutes(3)), DeckLoadState.Loaded, true, null));
        Assert.True(pane.HasTrack);
        pane.Toggle();
        Assert.True(pane.IsOpen);
        content.Handle(new DeckContentChanged(0, null, DeckLoadState.Loaded, false, null));
        Assert.False(pane.HasTrack);
        Assert.False(pane.IsOpen);
    }

    [Fact]
    public void Starts_closed_toggles_and_closes()
    {
        var pane = Pane();
        Assert.False(pane.IsOpen);
        pane.Toggle();
        Assert.True(pane.IsOpen);
        pane.Close();
        Assert.False(pane.IsOpen);
    }

    [Fact]
    public void The_chip_counts_the_pads_that_hold_a_cue()
    {
        var pane = Pane();
        Assert.Equal(0, pane.SetCount);
        IEventHandler<DeckHotCuesChanged> cues = pane.Card;
        cues.Handle(new DeckHotCuesChanged(0, [new HotCue(0, 1, CueColour.Pink, "A"), new HotCue(5, 9, CueColour.Blue)]));
        Assert.Equal(2, pane.SetCount);
        cues.Handle(new DeckHotCuesChanged(0, []));
        Assert.Equal(0, pane.SetCount);
    }

    [Fact]
    public void Pads_follow_the_apps_cues_and_send_commands()
    {
        var sender = new RecordingSender();
        var pane = Pane(sender);
        var pad = pane.Card.Pads[2];
        Assert.True(pad.IsEmpty);

        IEventHandler<DeckHotCuesChanged> cues = pane.Card;
        var changed = new DeckHotCuesChanged(0, [new HotCue(2, 65.4, CueColour.Pink, "Drop")]);
        cues.Handle(changed);
        Assert.True(pad.IsSet);
        Assert.Equal("1:05", pad.TimeText);
        Assert.Equal("Drop", pad.Name);

        pad.Click();
        Assert.True(pad.IsEditing);
        pad.EditName = "Hook";
        pad.PickColour(CueColour.Blue);
        var update = Assert.IsType<UpdateHotCue>(sender.Sent[^1]);
        Assert.Equal((0, 2, CueColour.Blue, "Hook"), (update.Deck, update.Pad, update.Colour, update.Name));
        pad.Save();
        Assert.False(pad.IsEditing);
    }

    [Fact]
    public void Clear_x_empties_the_name_and_the_pad_x_deletes_the_cue()
    {
        var sender = new RecordingSender();
        var pane = Pane(sender);
        var pad = pane.Card.Pads[2];
        IEventHandler<DeckHotCuesChanged> cues = pane.Card;
        cues.Handle(new DeckHotCuesChanged(0, [new HotCue(2, 65.4, CueColour.Pink, "Drop")]));

        pad.Click();
        Assert.Empty(sender.Sent);
        Assert.True(pad.HasEditName);
        pad.ClearName();
        Assert.Equal("", pad.EditName);
        Assert.False(pad.HasEditName);
        var update = Assert.IsType<UpdateHotCue>(Assert.Single(sender.Sent));
        Assert.Equal("", update.Name);

        pad.Delete();
        Assert.IsType<DeleteHotCue>(sender.Sent[^1]);
    }

    [Fact]
    public void The_pad_mode_icon_toggles_between_Play_and_Hold_through_the_App()
    {
        var sender = new RecordingSender();
        var pane = Pane(sender);
        var pad = pane.Card.Pads[1];
        IEventHandler<DeckHotCuesChanged> cues = pane.Card;
        cues.Handle(new DeckHotCuesChanged(0, [new HotCue(1, 5, CueColour.Pink)]));
        Assert.True(pad.IsPlayMode);
        Assert.Equal("Play on click", pad.ModeTip);

        pad.ToggleMode();
        Assert.Equal(HotCueTriggerMode.Hold, Assert.IsType<SetHotCueMode>(Assert.Single(sender.Sent)).Mode);
        Assert.True(pad.IsPlayMode);   // the pad changes only when the App answers

        cues.Handle(new DeckHotCuesChanged(0, [new HotCue(1, 5, CueColour.Pink, null, HotCueTriggerMode.Hold)]));
        Assert.True(pad.IsHoldMode);
        Assert.Equal("Play while held", pad.ModeTip);
    }

    [Fact]
    public void The_popover_has_no_save_or_delete_buttons()
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "Sholto.slnx"))) dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        var xaml = File.ReadAllText(Path.Combine(dir, "src", "Sholto.Interface.MainUI", "Views", "CuePane.axaml"));
        Assert.DoesNotContain("Content=\"Save\"", xaml);
        Assert.DoesNotContain("Content=\"Delete\"", xaml);
    }

    [Fact]
    public void An_empty_pad_sets_only_with_a_track()
    {
        var sender = new RecordingSender();
        var pane = Pane(sender);
        pane.Card.Pads[0].Click();
        Assert.Empty(sender.Sent);

        IEventHandler<DeckContentChanged> content = pane.Card;
        content.Handle(new DeckContentChanged(0, new DeckTrack("/a.mp3", "T", "A", TimeSpan.FromMinutes(3)), DeckLoadState.Loaded, true, null));
        pane.Card.Pads[0].Click();
        Assert.IsType<SetHotCueAtPlayhead>(Assert.Single(sender.Sent));
    }
}
