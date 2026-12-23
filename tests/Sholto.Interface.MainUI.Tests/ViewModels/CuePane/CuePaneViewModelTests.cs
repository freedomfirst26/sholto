using Microsoft.Extensions.Options;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.CuePane;
using Sholto.Interface.MainUI.ViewModels.Memory;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.Interface.MainUI.Tests.ViewModels.CuePane;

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
        var card = new CueDeckCardViewModel(0, new NoEvents(), sender);
        return new CuePaneViewModel(card, new MemoryListViewModel(new MemoryCommands(0, sender)), Options.Create(new CuePaneOptions()), new FixedMotionPreference(false));
    }

    [Fact]
    public void Tab_shows_only_with_a_track_and_the_panel_closes_on_eject()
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

    private static void Load(CuePaneViewModel pane) =>
        ((IEventHandler<DeckContentChanged>)pane.Card).Handle(new DeckContentChanged(0, new DeckTrack("/a.mp3", "T", "A", TimeSpan.FromMinutes(3)), DeckLoadState.Loaded, true, null));

    private static void Cues(CuePaneViewModel pane, params HotCue[] cues) =>
        ((IEventHandler<DeckHotCuesChanged>)pane.Card).Handle(new DeckHotCuesChanged(0, cues));

    [Fact]
    public void Loading_a_track_with_hot_cues_opens_the_pane()
    {
        var pane = Pane();
        Load(pane);
        Cues(pane, new HotCue(0, 10, CueColour.Pink, ""));
        Assert.True(pane.IsOpen);
    }

    [Fact]
    public void Loading_a_track_without_hot_cues_leaves_it_closed_and_closes_an_open_one()
    {
        var pane = Pane();
        Load(pane);
        Cues(pane);
        Assert.False(pane.IsOpen);
        pane.Toggle();
        Load(pane);
        ((IEventHandler<DeckContentChanged>)pane.Card).Handle(new DeckContentChanged(0, null, DeckLoadState.Loading, false, null));
        Load(pane);
        Cues(pane);
        Assert.False(pane.IsOpen);
    }

    private static void Memory(CuePaneViewModel pane, params MemoryPoint[] points) => pane.Memory.SetPoints(points);

    private static readonly MemoryPoint Flag = new(7, 12, null, CueColour.Red, "In", false);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_track_with_only_memory_opens_on_the_memory_side_whichever_list_comes_first(bool hotFirst)
    {
        var pane = Pane();
        Load(pane);
        if (hotFirst) { Cues(pane); Assert.False(pane.IsOpen); Memory(pane, Flag); }
        else { Memory(pane, Flag); Assert.False(pane.IsOpen); Cues(pane); }
        Assert.True(pane.IsOpen);
        Assert.True(pane.IsMemorySide);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_track_with_both_opens_on_the_hot_cues(bool hotFirst)
    {
        var pane = Pane();
        Load(pane);
        if (!hotFirst) Memory(pane, Flag);
        Cues(pane, new HotCue(0, 10, CueColour.Pink, ""));
        if (hotFirst) Memory(pane, Flag);
        Assert.True(pane.IsOpen);
        Assert.True(pane.IsHotSide);
    }

    [Fact]
    public void Saving_the_first_memory_cue_mid_set_does_not_open_the_pane()
    {
        var pane = Pane();
        Load(pane);
        Cues(pane);
        Memory(pane);
        Assert.False(pane.IsOpen);
        Memory(pane, Flag);
        Assert.False(pane.IsOpen);
    }

    [Fact]
    public void Opened_by_hand_it_starts_on_the_hot_cues_and_the_switch_changes_side()
    {
        var pane = Pane();
        Load(pane);
        Cues(pane);
        Memory(pane, Flag);
        pane.Close();
        pane.Toggle();
        Assert.True(pane.IsHotSide);
        pane.ShowMemory();
        Assert.True(pane.IsMemorySide);
        Assert.False(pane.IsHotSide);
        pane.ShowHotCues();
        Assert.True(pane.IsHotSide);
        Assert.True(pane.IsOpen);
    }

    [Fact]
    public void Rename_on_the_waveform_opens_the_memory_side_and_asks_for_that_row()
    {
        var pane = Pane();
        Load(pane);
        Memory(pane, Flag);
        var asked = new List<MemoryRowViewModel>();
        pane.MemoryEditRequested += asked.Add;
        pane.EditMemory(99);
        Assert.False(pane.IsOpen);
        pane.EditMemory(7);
        Assert.True(pane.IsOpen && pane.IsMemorySide);
        Assert.Same(pane.Memory.RowFor(7), Assert.Single(asked));
    }

    [Fact]
    public void Closed_by_the_dj_stays_closed_when_a_cue_is_added_later()
    {
        var pane = Pane();
        Load(pane);
        Cues(pane, new HotCue(0, 10, CueColour.Pink, ""));
        pane.Close();
        Cues(pane, new HotCue(0, 10, CueColour.Pink, ""), new HotCue(1, 20, CueColour.Blue, ""));
        Assert.False(pane.IsOpen);
    }

    [Fact]
    public void Setting_the_first_cue_mid_set_does_not_open_the_pane()
    {
        var pane = Pane();
        Load(pane);
        Cues(pane);
        Cues(pane, new HotCue(0, 10, CueColour.Pink, ""));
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
        Assert.Equal("Play mode: tap to jump and keep playing (click for Hold)", pad.ModeTip);

        pad.ToggleMode();
        Assert.Equal(HotCueTriggerMode.Hold, Assert.IsType<SetHotCueMode>(Assert.Single(sender.Sent)).Mode);
        Assert.True(pad.IsPlayMode);   // the pad changes only when the App answers

        cues.Handle(new DeckHotCuesChanged(0, [new HotCue(1, 5, CueColour.Pink, null, HotCueTriggerMode.Hold)]));
        Assert.True(pad.IsHoldMode);
        Assert.Equal("Hold mode: plays only while held (click for Play)", pad.ModeTip);
    }

    [Fact]
    public void The_popover_has_no_save_or_delete_buttons()
    {
        var xaml = File.ReadAllText(new RepoFolder().Combine("src", "Sholto.Interface.MainUI", "Views", "CuePane.axaml"));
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
