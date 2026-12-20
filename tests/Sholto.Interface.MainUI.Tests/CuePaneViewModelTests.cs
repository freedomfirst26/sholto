using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.CuePane;

namespace Sholto.Interface.MainUI.Tests;

public class CuePaneViewModelTests
{
    private sealed class MemoryStore : ICuePaneStore
    {
        public Dictionary<string, string> Values { get; } = [];
        public string? Load(string key) => Values.GetValueOrDefault(key);
        public void Save(string key, string value) => Values[key] = value;
    }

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

    private static CuePaneViewModel Pane(MemoryStore store, RecordingSender? sender = null)
    {
        sender ??= new();
        var card = new CueDeckCardViewModel(0, new NoEvents(), sender, new CueTimeText());
        return new CuePaneViewModel(card, "deck1", store, Options.Create(new CuePaneOptions()));
    }

    [Fact]
    public void Starts_closed_at_the_default_width_and_remembers_open_and_width()
    {
        var store = new MemoryStore();
        var pane = Pane(store);
        Assert.False(pane.IsOpen);
        Assert.Equal(460, pane.Width);

        pane.SetWidth(500);
        pane.Toggle();

        var again = Pane(store);
        Assert.True(again.IsOpen);
        Assert.Equal(500, again.Width);
        again.Close();
        Assert.False(Pane(store).IsOpen);
    }

    [Fact]
    public void Tab_shows_only_with_a_track_and_the_panel_closes_on_eject()
    {
        var pane = Pane(new MemoryStore());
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
    public void Width_is_clamped_and_total_adds_the_tab()
    {
        var pane = Pane(new MemoryStore());
        pane.SetWidth(10);
        Assert.Equal(300, pane.Width);
        pane.SetWidth(5000);
        Assert.Equal(640, pane.Width);
        Assert.Equal(640 + 16, pane.TotalWidth);
    }

    [Fact]
    public void Unusable_saved_text_leaves_the_defaults()
    {
        var store = new MemoryStore();
        store.Values["deck1"] = "{not json";
        Assert.Equal(460, Pane(store).Width);
    }

    [Fact]
    public void Pads_follow_the_apps_cues_and_send_commands()
    {
        var sender = new RecordingSender();
        var pane = Pane(new MemoryStore(), sender);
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
        var pane = Pane(new MemoryStore(), sender);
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
        var pane = Pane(new MemoryStore(), sender);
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
        var pane = Pane(new MemoryStore(), sender);
        pane.Card.Pads[0].Click();
        Assert.Empty(sender.Sent);

        IEventHandler<DeckContentChanged> content = pane.Card;
        content.Handle(new DeckContentChanged(0, new DeckTrack("/a.mp3", "T", "A", TimeSpan.FromMinutes(3)), DeckLoadState.Loaded, true, null));
        pane.Card.Pads[0].Click();
        Assert.IsType<SetHotCueAtPlayhead>(Assert.Single(sender.Sent));
    }
}
