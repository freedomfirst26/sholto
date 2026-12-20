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
        var card = new CueDeckCardViewModel(0, new NoEvents(), sender, new MemoryCommands(0, sender), new CueTimeText());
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
        pad.Save();
        Assert.False(pad.IsEditing);
        var update = Assert.IsType<UpdateHotCue>(Assert.Single(sender.Sent));
        Assert.Equal((0, 2, CueColour.Blue, "Hook"), (update.Deck, update.Pad, update.Colour, update.Name));
    }

    [Fact]
    public void An_empty_pad_sets_only_with_a_track_and_memory_rows_track_the_list()
    {
        var sender = new RecordingSender();
        var pane = Pane(new MemoryStore(), sender);
        pane.Card.Pads[0].Click();
        Assert.Empty(sender.Sent);

        IEventHandler<DeckContentChanged> content = pane.Card;
        content.Handle(new DeckContentChanged(0, new DeckTrack("/a.mp3", "T", "A", TimeSpan.FromMinutes(3)), DeckLoadState.Loaded, true, null));
        pane.Card.Pads[0].Click();
        Assert.IsType<SetHotCueAtPlayhead>(Assert.Single(sender.Sent));

        IEventHandler<DeckMemoryChanged> memory = pane.Card;
        memory.Handle(new DeckMemoryChanged(0, [new MemoryPoint(1, 5, null, CueColour.Red, "In", false), new MemoryPoint(2, 30, 38, CueColour.Aqua, null, false)]));
        Assert.Equal(2, pane.Card.Memory.Count);
        Assert.True(pane.Card.Memory[1].IsLoop);
        memory.Handle(new DeckMemoryChanged(0, [new MemoryPoint(2, 30, 38, CueColour.Aqua, null, false)]));
        Assert.Single(pane.Card.Memory);
    }
}
