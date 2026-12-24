using Sholto.App.Audio.Decks;
using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.RekordboxImport;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Harness.Ui;

public sealed class DemoStateSeeder(IEventPublisher publisher, MainViewModel vm, Deck deck1, Deck deck2, IUiSettler settler) : IDemoStateSeeder
{
    // The bar the made-up song's first DROP section starts on.
    private const int FirstDropBar = 34;

    private readonly IEventPublisher _publisher = publisher;
    private readonly MainViewModel _vm = vm;
    private readonly Deck _deck1 = deck1;
    private readonly Deck _deck2 = deck2;
    private readonly IUiSettler _settler = settler;

    /// <summary>Deck 1's memory as a DJ would have built it, for the docs picture ("MemoryDemo"): the harness has no
    /// memory store, so the App's state events are published the way the memory and loop areas publish them. On the
    /// beats round the playhead (the waveform shows about three bars): three memory cues (one named), two saved loops
    /// (the later one active), two hot cues and a running 2-beat loop that is also a saved loop; then the
    /// slide-out shows its memory side. Pause the deck first so the playhead stays inside the loop.</summary>
    public void SeedMemory()
    {
        var deck = _deck1;
        var basic = deck.Analysis.Basic ?? throw new InvalidOperationException("MemoryDemo needs an analysed deck 1.");
        var beat = 60.0 / basic.Bpm;
        var first = basic.DownbeatTimes.Length > 0 ? basic.DownbeatTimes[0] : 0;
        var playhead = deck.PlayPosition * basic.Peaks.Min.Length * basic.Peaks.SecondsPerPeak; // PlayPosition is 0-1
        var at = first + Math.Round((playhead - first) / beat) * beat; // the beat nearest the playhead
        double B(double beats) => at + beats * beat;
        _publisher.Publish(new DeckMemoryChanged(0,
        [
            new MemoryPoint(1, B(-2), null, CueColour.Red, null, false),
            new MemoryPoint(2, B(-1), B(1), CueColour.Orange, null, false),
            new MemoryPoint(3, B(3), null, CueColour.Green, "Vocal in", false),
            new MemoryPoint(4, B(4), B(6), CueColour.Aqua, "Break", true),
            new MemoryPoint(5, B(8), null, CueColour.Red, null, false),
        ]));
        _publisher.Publish(new DeckHotCuesChanged(0,
        [
            new HotCue(0, B(2), CueColour.Pink, "Drop"),
            new HotCue(1, B(7), CueColour.Blue, "Vocal in"),
            new HotCue(2, B(10), CueColour.Yellow),
        ]));
        _publisher.Publish(new DeckLoopChanged(0, true, B(-1), B(1)));
        _settler.Settle();
        var pane = _vm.CuePane1 ?? throw new InvalidOperationException("MemoryDemo needs deck 1's slide-out.");
        if (!pane.IsOpen) pane.Toggle();
        pane.ShowMemory();
        _settler.Settle();
    }

    /// <summary>Both decks' cues as a DJ would have set them, for the cue-panel picture ("CuePanelsDemo"): the harness has no
    /// cue store, so the App's state events are published (made-up positions and names), then both panels slide out.</summary>
    public void SeedCuePanels()
    {
        _publisher.Publish(new DeckHotCuesChanged(0,
        [
            new HotCue(0, 8, CueColour.Pink, "Intro"), new HotCue(1, 32, CueColour.Red, "Verse"),
            new HotCue(2, 64.5, CueColour.Orange, "Bassline drop"), new HotCue(3, 96, CueColour.Yellow, "Second build"),
            new HotCue(4, 120, CueColour.Green, "Break"), new HotCue(5, 152, CueColour.Aqua, "Vocal break"),
            new HotCue(6, 180, CueColour.Blue), new HotCue(7, 210, CueColour.Purple, "Outro"),
        ]));
        _publisher.Publish(new DeckMemoryChanged(0,
        [
            new MemoryPoint(1, 16, null, CueColour.Red, "Vocal in", false),
            new MemoryPoint(2, 120, 128, CueColour.Aqua, "Break loop", true),
            new MemoryPoint(3, 190, null, CueColour.Green, null, false),
        ]));
        _publisher.Publish(new DeckHotCuesChanged(1,
        [
            new HotCue(0, 4, CueColour.Green), new HotCue(1, 48, CueColour.Yellow, "Chorus"),
            new HotCue(4, 140, CueColour.Pink, "Switch"),
        ]));
        _publisher.Publish(new DeckMemoryChanged(1, [new MemoryPoint(1, 30, null, CueColour.Orange, "Mix out", false)]));
        _settler.Settle();
        // A track with cues opens its panel by itself on load; open whichever is still shut.
        if (_vm.CuePane1 is { IsOpen: false } pane1) pane1.Toggle();
        if (_vm.CuePane2 is { IsOpen: false } pane2) pane2.Toggle();
        _settler.Settle();
    }

    /// <summary>What the assistant's seek, set_hot_cue and its name leave on screen, for the website's assistant clip
    /// ("AssistantCue"): paused deck 2 jumps to the made-up song's first drop, with a named cue there in the App's default colour.</summary>
    public void SeedAssistantCue()
    {
        var basic = _deck2.Analysis.Basic ?? throw new InvalidOperationException("AssistantCue needs an analysed deck 2.");
        var drop = basic.DownbeatTimes[FirstDropBar];
        _deck2.SeekToFraction(drop / (basic.Peaks.Min.Length * basic.Peaks.SecondsPerPeak));
        _publisher.Publish(new DeckHotCuesChanged(1, [new HotCue(0, drop, CueColour.Green, "Drop")]));
        _settler.Settle();
    }

    public void SeedRekordboxImport()
    {
        // Settings ▸ Import rekordbox library… finished (the harness runs no import): made-up counts and three
        // made-up rekordbox paths that are not in the demo library, never real ones. The modal opens on the event.
        _publisher.Publish(new RekordboxImportChanged(
            RekordboxImportPhase.Finished, 0, 0,
            new RekordboxImportReport(
                SongsInFile: 21, SongsMatched: 18,
                NotFound:
                [
                    "C:/Users/demo/Music/Promos/Tessellate - Copper Skyline (Original Mix).mp3",
                    "C:/Users/demo/Music/Promos/Umbra Lane - Slow Comet.aiff",
                    "E:/Crates/Vintage/Wren Calloway - Harbour Lights (1998 Remaster).flac",
                ],
                HotCuesAdded: 96, MemoryCuesAdded: 41, SavedLoopsAdded: 12, CuePointsSet: 15,
                GridsImported: 17, GridsSkipped: 1, RatingsSet: 14,
                CratesCreated: 5, CratesUpdated: 1, CrateSongsAdded: 63),
            null));
        _settler.Settle();
    }
}
