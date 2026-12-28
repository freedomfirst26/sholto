using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sholto.App;
using Sholto.App.Audio.Decks;
using Sholto.App.Decks;
using Sholto.App.Audio.Loading;
using Sholto.Data.Assistant;
using Sholto.Data.Analysis;
using Sholto.Data.Folders;
using Sholto.Data.Health;
using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Output;
using Sholto.Data.Recording;
using Sholto.Data.RekordboxImport;
using Sholto.Data.Stems;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Tracklist;
using Sholto.Data.VocalClash;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Views;
using Sholto.App.ExternalTools.Checks;
using Sholto.App.ExternalTools.Discovery;
using Sholto.Interface.Bench.Behaviour;
using Sholto.Interface.Bench.Controller;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Scenario;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Stems;
using MusicalKey = Sholto.App.Analysis.Harmony.Key;
using IKeyFactory = Sholto.App.Analysis.Harmony.IKeyFactory;
using Sholto.Interface.MainUI.Harness.Appearance;
using Sholto.Interface.MainUI.Harness.Showcase;
using Sholto.Interface.MainUI.Harness.State;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Harness.Ui;

/// <summary>
/// Handles the ui-only scenario actions (key, type, wait, click, screenshot) that
/// <see cref="ScenarioRunner"/> hands off via
/// <c>OnUiAction</c> — real <c>Avalonia.Headless</c> input against the real
/// <see cref="MainWindow"/>, so a scenario's "press 1" or "click the first
/// track" is exactly the same gesture a person makes.
///
/// key and click are tracked: a small set of observable VM/deck fields is
/// snapshotted before and after, and only the fields that actually changed are
/// recorded as an <see cref="InteractionOutcome"/> in <see cref="Outcomes"/> —
/// the record of "did this do anything", not just "did it throw".
/// </summary>
/// <param name="window">The real main window the input is sent to.</param>
/// <param name="vm">The main view model whose observable fields are snapshotted.</param>
/// <param name="gestureHost">Composes the real gesture recognizer / command bus /
/// Orchestrator stack that "gesture" and "midi" steps drive — see
/// <see cref="GestureHost"/>.</param>
/// <param name="core">The headless core: the decks' ports and the library, read and driven directly
/// because the view model projects the App's events and no longer exposes them.</param>
/// <param name="decks">The concrete Deck1 and Deck2 behind the view model (index 0 and 1),
/// for the internal members the view model's ports do not expose.</param>
/// <param name="gestureFactory">Turns a "gesture" step into the <c>ControllerEvent</c> it names.</param>
/// <param name="snapshot">Reads the observable core/deck fields a step is diffed on.</param>
/// <param name="diff">Finds which of them changed.</param>
/// <param name="showcase">Makes up the analysis an "analyse" step gives a loaded deck.</param>
/// <param name="keys">Parses the Camelot codes of "analyse" and "row" steps.</param>
/// <param name="publisher">The bus a "controller" step announces the controller's connection on.</param>
/// <param name="demoLibrary">The real library database the "scan" and "database" steps use, filled with made-up crates and tags.</param>
/// <param name="transition">The last phrase-transition state the App published, for the "state" block and the step diffs.</param>
/// <param name="settler">Lets posted work land between steps.</param>
/// <param name="demos">Publishes the made-up state the demo click targets show.</param>
/// <param name="tour">Drives the first-run tour.</param>
public sealed class UiScenarioDriver(MainWindow window, MainViewModel vm, GestureHost gestureHost, CoreStack core, IReadOnlyList<Deck> decks,
    IScenarioGestureFactory gestureFactory, ICoreSnapshot snapshot, IStateDiff diff, IShowcaseAnalysisFactory showcase,
    IKeyFactory keys, IEventPublisher publisher, IDemoLibrary demoLibrary, ITransitionWatch transition,
    IUiSettler settler, IDemoStateSeeder demos, ITourDriver tour, DemoSetLists? setLists = null)
{
    /// <summary>A real pointer click on the visible control of this name; with an index, on that one of several ("Named:JoinButton").</summary>
    private const string NamedTargetPrefix = "Named:";

    private readonly DemoSetLists? _setLists = setLists;

    /// <summary>How long a screenshot lets background work (preview bakes, posted analysis events) land
    /// before it captures, ticking the performance clock so the decks' play positions are current.</summary>
    private const int SettleMs = 400;

    /// <summary>How long an "analyse" step waits for its deck's track to finish loading.</summary>
    private const int LoadTimeoutMs = 15000;

    /// <summary>The most real time a "wait" step takes, however far it moves the decks.</summary>
    private const int MaxWaitSettleMs = 3000;

    /// <summary>How long an "analyse" step waits for the deck's own key finder to answer.</summary>
    private const int KeyFinderTimeoutMs = 60000;

    /// <summary>The click targets that drive the first-run tour start with this.</summary>
    private const string TourTargetPrefix = "Tutorial:";

    /// <summary>A real pointer click on a button of the tour's card ("TourCard:BackButton", "TourCard:NextButton").</summary>
    private const string TourCardPrefix = "TourCard:";

    /// <summary>The made-up set stands at this stage of playing ("SetPlay:Armed").</summary>
    private const string SetPlayTargetPrefix = "SetPlay:";

    // The middle of the hot-cue tab's nub, from the tab's left edge.
    private const double CueTabNubX = 9;

    // Where the pointer rests for the next screenshots, or null: changing the render scale loses the hover.
    private Avalonia.Point? _pointerRest;

    private const string StarTargetPrefix = "Star:";

    /// <summary>"Transition:Pencil", "Transition:Length16", "Transition:PrimaryButton": a named button of the countdown chip or its editor.</summary>
    private const string TransitionTargetPrefix = "Transition:";

    private const int StarCount = 5;

    private readonly MainWindow _window = window;
    private readonly MainViewModel _vm = vm;
    private readonly CoreStack _core = core;
    private readonly GestureHost _gestureHost = gestureHost;
    private readonly IScenarioGestureFactory _gestureFactory = gestureFactory;
    private readonly ICoreSnapshot _snapshot = snapshot;
    private readonly IStateDiff _diff = diff;
    private readonly IShowcaseAnalysisFactory _showcase = showcase;
    private readonly IKeyFactory _keys = keys;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IDemoLibrary _demoLibrary = demoLibrary;
    private readonly ITransitionWatch _transition = transition;
    private readonly IUiSettler _settler = settler;
    private readonly IDemoStateSeeder _demos = demos;
    private readonly ITourDriver _tour = tour;

    /// <summary>The concrete Deck1 and Deck2 (index 0 and 1) this driver snapshots.</summary>
    public IReadOnlyList<Deck> Decks { get; } = decks;

    public List<InteractionOutcome> Outcomes { get; } = [];
    public List<GestureOutcome> GestureOutcomes { get; } = [];
    public List<AppearanceCapture> Captures { get; } = [];

    /// <summary>Where the phrase transition stands now, with each deck's fractional bar.</summary>
    public TransitionStateSnapshot Transition() => new(_transition.Latest, _transition.Stages, _transition.Settings, _core.Decks);

    /// <summary>The transition as it stood after each step that changed its stage, so the decks' bars and the
    /// incoming error are read on the frame the stage changed (the line, for Done), not only at the end.</summary>
    public List<TransitionStateSnapshot> TransitionTimeline { get; } = [];

    public void Handle(ScenarioAction a)
    {
        Run(a);
        if (_transition.Stages.Count != _timelineStages)
        {
            _timelineStages = _transition.Stages.Count;
            TransitionTimeline.Add(Transition());
        }
    }

    private int _timelineStages;

    private void Run(ScenarioAction a)
    {
        switch (a.Action)
        {
            case "scan":
                Outcomes.Add(Track("scan", $"scan {a.Dir}", () => Scan(a.Dir!)));
                break;
            case "key":
                Outcomes.Add(Track("key", $"key {a.Key}", () => PressKey(a.Key!, a.Shifted ?? false, a.Ctrl ?? false)));
                break;
            case "type":
                Outcomes.Add(Track("type", $"type \"{a.Text}\"", () => TypeText(a.Text!)));
                break;
            case "wait":
                // The runner has already advanced the decks; this lets posted work land and ticks the clock.
                // Nothing else needs a long wait's real time, so only its first MaxWaitSettleMs are spent.
                _settler.Settle(Math.Min((int)(a.Seconds!.Value * 1000), MaxWaitSettleMs));
                break;
            case "click":
                int index = a.Index ?? 0;
                Outcomes.Add(Track("click", $"click {a.Target}[{index}]", () => ClickTarget(a.Target!, index)));
                break;
            case "screenshot":
                Captures.Add(Screenshot(a.Out!, a.Scale ?? 1, a.Seconds is { } settle ? (int)(settle * 1000) : SettleMs));
                break;
            case "frametime":
                FrameTime(a.Index ?? 60);
                break;
            case "analyse":
                Outcomes.Add(Track("analyse", $"analyse deck {a.Deck}", () => Analyse(a.Deck!.Value, a.Seconds!.Value, a.Camelot, a.Db, a.Track, a.Vocals, a.Lufs, a.StemsPercent, a.Bpm)));
                break;
            case "controller":
                Outcomes.Add(Track("controller", $"controller {(a.On!.Value ? "plugged in" : "unplugged")}", () =>
                {
                    _publisher.Publish(new DeviceConnectionChanged(a.On!.Value));
                    Dispatcher.UIThread.RunJobs();
                }));
                break;
            case "dropout":
                // The audio tears now: announced as the detectors would, so the top bar flashes and the playing decks mark it.
                Outcomes.Add(Track("dropout", "dropout", () =>
                {
                    _publisher.Publish(new AudioDropout(DateTimeOffset.UtcNow, DropoutSource.StreamXrun, TimeSpan.FromMilliseconds(500)));
                    Dispatcher.UIThread.RunJobs();
                }));
                break;
            case "analysing":
                // A Track List analysis part-way through, announced as the App would: the button turns into its stop ring.
                Outcomes.Add(Track("analysing", $"analysing {a.Done}/{a.Total}", () =>
                {
                    _publisher.Publish(new TrackListAnalysisProgressChanged(a.Done!.Value, a.Total!.Value, 0, true));
                    Dispatcher.UIThread.RunJobs();
                }));
                break;
            case "database":
                // The library database is "up": the demo crates and tags are filed through the real services, which
                // are attached to the library (it announces the database), so Glance asks them for its rail and chips.
                Outcomes.Add(Track("database", "library database attached", () =>
                {
                    RunPumping(_demoLibrary.SeedAsync(_core.Library));
                    _settler.Settle();
                }));
                break;
            case "row":
                Outcomes.Add(Track("row", $"row {Path.GetFileName(a.Track)}", () => Row(a.Track!, a.Bpm!.Value, a.Camelot)));
                break;
            case "gesture":
                GestureOutcomes.Add(Gesture(a));
                break;
            case "midi":
                GestureOutcomes.Add(Midi(a));
                break;
            default:
                throw new NotSupportedException($"UiScenarioDriver doesn't handle \"{a.Action}\"");
        }
    }

    /// <summary>Build the named ControllerEvent (<see cref="ScenarioGestureFactory"/>)
    /// and send it through the real pipeline (<see cref="GestureHost.SendGesture"/>),
    /// diffing deck/VM state around it exactly like <see cref="Track"/> does for
    /// key/click — an outcome with an empty Changed means the gesture ran but
    /// visibly moved nothing, which is the finding a harness must not hide.</summary>
    private GestureOutcome Gesture(ScenarioAction a)
    {
        var evt = _gestureFactory.Create(a);
        var before = Snapshot();
        _gestureHost.SendGesture(evt);
        var after = Snapshot();
        return new GestureOutcome
        {
            Action = "gesture",
            Description = $"gesture {a.Event} deck={a.Deck}",
            ControllerEvent = evt.ToString(),
            Changed = _diff.Between(before, after),
        };
    }

    /// <summary>Translate the raw note/CC through the FLX-4 mapping
    /// (<see cref="GestureHost.SendMidiNote"/>/<see cref="GestureHost.SendMidiCc"/>)
    /// — one layer above <see cref="Gesture"/> — and, if it resolved, send the
    /// result through the same pipeline. <see cref="GestureOutcome.ControllerEvent"/>
    /// is null when the wire number is unmapped, same as it would be on real
    /// hardware.</summary>
    private GestureOutcome Midi(ScenarioAction a)
    {
        var before = Snapshot();
        Sholto.Interface.Controller.Midi.ControllerEvent? evt = a.Note is { } note
            ? _gestureHost.SendMidiNote(a.MidiChannel!.Value, note, a.Velocity ?? (a.IsDown ?? true ? 127 : 0), a.IsDown ?? true)
            : _gestureHost.SendMidiCc(a.MidiChannel!.Value, a.Cc!.Value, a.CcValue!.Value);
        var after = Snapshot();
        string what = a.Note is { } n ? $"note 0x{n:X2}" : $"cc 0x{a.Cc:X2}={a.CcValue}";
        return new GestureOutcome
        {
            Action = "midi",
            Description = $"midi ch={a.MidiChannel} {what}",
            ControllerEvent = evt?.ToString(),
            Changed = _diff.Between(before, after),
        };
    }

    /// <summary>Real filesystem scan through the same <c>ITrackScanner</c> the
    /// app uses (<see cref="BenchAppFactory.Create"/> wires a real
    /// <c>TrackScanner</c>, not a fake) — no DB factory, so scanned tracks never
    /// persist, matching every other Bench run being throwaway.
    /// <c>LibrarySession.ScanAsync</c> posts its final "apply the scan to the rows"
    /// step through the app thread (Avalonia's <c>Dispatcher.UIThread</c> here) — a plain
    /// <c>.GetAwaiter().GetResult()</c> on this (the UI) thread would block
    /// waiting for a dispatcher job that can only ever run on this same,
    /// now-blocked thread. So this pumps the dispatcher queue while it waits
    /// instead of just blocking on it.</summary>
    /// <summary>Scans over the demo database, so each track has the id the crates and tags are filed under.</summary>
    private void Scan(string dir) => RunPumping(ScanAsync(dir));

    private async Task ScanAsync(string dir) => await _core.Library.ScanAsync(dir, await _demoLibrary.OpenAsync());

    private T RunPumpingResult<T>(Task<T> task)
    {
        RunPumping(task);
        return task.Result;
    }

    private void RunPumping(Task task)
    {
        while (!task.IsCompleted)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(1);
        }
        task.GetAwaiter().GetResult(); // rethrow, if it faulted
    }

    /// <summary>Gives the track loaded on <paramref name="deck"/> a made-up analysis (waveform, grid,
    /// BPM, stems, and the key if one is given), as if the analysers had finished: the harness has none, so
    /// without this a loaded deck shows no waveform. Goes through the deck's real
    /// <c>TrackAnalysis</c>, so every consumer reacts exactly as it does to real results.</summary>
    private void Analyse(int deck, double seconds, string? camelot, string? db = null, string? realTrack = null, bool? vocals = null, double? lufs = null, int? stemsPercent = null, double? bpm = null)
    {
        // A key-press load decodes off the UI thread; the deck swaps in a fresh TrackAnalysis when the
        // samples land, so wait for that before filling it.
        var until = DateTime.UtcNow.AddMilliseconds(LoadTimeoutMs);
        while (!Decks[deck - 1].IsLoaded && DateTime.UtcNow < until)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(10);
        }
        if (!Decks[deck - 1].IsLoaded)
            throw new InvalidOperationException($"analyse: nothing loaded on deck {deck} after {LoadTimeoutMs} ms");
        var analysis = Decks[deck - 1].Analysis;
        var keyFound = analysis.Has<KeyAnalysis>();
        if (db is not null && realTrack is not null)
        {
            var stored = RunPumpingResult(_demoLibrary.RealAnalysisAsync(db, realTrack))
                ?? throw new InvalidOperationException($"analyse: no stored analysis for {realTrack} in {db}");
            analysis.Set(stored);
        }
        else analysis.Set(_showcase.Create(seconds, bpm) with { LoudnessLufs = lufs });
        if (_keys.TryFromCamelot(camelot, out var key)) analysis.Set(new KeyAnalysis(key));
        // Stems "landed" so the stem chips show; nothing reads the files unless a stem is played, and the
        // harness plays no audio.
        // With a percentage they are still being made, so the status chip shows instead.
        if (stemsPercent is { } percent) analysis.Set(new StemsStatus(StemsState.Separating, percent));
        else analysis.Set(new StemPaths(Path.Combine(Path.GetTempPath(), "sholto-harness-showcase-stems")));
        if (vocals is { } sung) analysis.Set<IReadOnlyList<VocalRegion>>(sung ? MadeUpVocals(seconds) : []);
        _settler.Settle();
        if (_keys.TryFromCamelot(camelot, out var madeUp)) KeepKey(deck, analysis, new KeyAnalysis(madeUp), keyFound);
    }

    /// <summary>The deck's own key finder runs on the silent demo file and answers after the made-up key, so this waits
    /// for that answer and puts <paramref name="key"/> back, on the deck and on its library row.</summary>
    private void KeepKey(int deck, TrackAnalysis analysis, KeyAnalysis key, bool found)
    {
        var before = analysis.Get<KeyAnalysis>();
        var until = DateTime.UtcNow.AddMilliseconds(KeyFinderTimeoutMs);
        while (!found && ReferenceEquals(analysis.Get<KeyAnalysis>(), before) && DateTime.UtcNow < until) _settler.Settle();
        analysis.Set(key);
        _settler.Settle();
        if (_core.Decks.DeckFor(deck - 1).LoadedTrack is { } track && Decks[deck - 1].Analysis.Basic is { } basic)
            _core.Library.ApplyReanalysis(track.FilePath, basic.Bpm, key.Key);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>24 s of vocal from 20 s, repeating every 40 s, up to <paramref name="seconds"/>.</summary>
    private List<VocalRegion> MadeUpVocals(double seconds)
    {
        var regions = new List<VocalRegion>();
        for (var start = 20.0; start < seconds; start += 40) regions.Add(new VocalRegion(start, Math.Min(start + 24, seconds)));
        return regions;
    }

    /// <summary>Shows a BPM (and a key, if given) on a library row, the way a finished analysis does.</summary>
    private void Row(string track, double bpm, string? camelot)
    {
        MusicalKey? key = _keys.TryFromCamelot(camelot, out var k) ? k : null;
        _core.Library.ApplyReanalysis(Path.GetFullPath(track), bpm, key);
        Dispatcher.UIThread.RunJobs();
    }

    private InteractionOutcome Track(string action, string description, Action act)
    {
        var before = Snapshot();
        act();
        var after = Snapshot();
        return new InteractionOutcome { Action = action, Description = description, Changed = _diff.Between(before, after) };
    }

    /// <summary>The core's and decks' fields, plus what the view model shows.</summary>
    private Dictionary<string, object?> Snapshot()
    {
        var fields = _snapshot.Take(_core, Decks);
        fields["SelectedTrackIndex"] = _vm.SelectedTrackIndex;
        fields["TracksCount"] = _vm.Tracks.Count;
        fields["IsSearchOpen"] = _vm.IsSearchOpen;
        fields["Glance.Query"] = _vm.Glance.Query;
        fields["Glance.Chips"] = _vm.Glance.Chips.Count;
        fields["Glance.Rows"] = _vm.Glance.Rows.Count;
        fields["Glance.Target"] = _vm.Glance.Target;
        fields["Crossfader.Vm"] = _vm.Crossfader;
        fields["Tutorial.StepId"] = _vm.Tutorial?.CurrentStep?.Id;
        fields["Tutorial.IsShowing"] = _vm.Tutorial?.IsShowing ?? false;
        fields["Tutorial.MenuOpen"] = _vm.Tutorial?.Menu.IsOpen ?? false;
        var transition = _transition.Latest;
        fields["Transition.Stage"] = transition?.Stage.ToString();
        fields["Transition.ToDeck"] = transition?.ToDeck;
        fields["Transition.FromBar"] = transition?.FromBar;
        fields["Transition.ToBar"] = transition?.ToBar;
        return fields;
    }

    /// <summary>Presses and releases a named <see cref="Key"/> (e.g. "D1", "Space",
    /// "M", "Escape") with Shift and/or Ctrl held if asked. <see cref="MainWindow.OnGlobalKeyDown"/>
    /// only reads <c>e.Key</c> and <c>e.KeyModifiers</c> — never the physical-key/
    /// text-symbol pair — so <see cref="PhysicalKey.None"/> and a null symbol are
    /// honest here, not a workaround.</summary>
    private void PressKey(string keyName, bool shifted, bool ctrl)
    {
        var key = Enum.Parse<Key>(keyName, ignoreCase: true);
        var mods = (shifted ? RawInputModifiers.Shift : RawInputModifiers.None) | (ctrl ? RawInputModifiers.Control : RawInputModifiers.None);
        _window.KeyPress(key, mods, PhysicalKey.None, null);
        _window.KeyRelease(key, mods, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Sends <paramref name="text"/> to the focused element as text input.</summary>
    private void TypeText(string text)
    {
        _window.KeyTextInput(text);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Clicks the centre of row <paramref name="index"/> of the named
    /// control. "TrackList" (the library <see cref="ListBox"/>, named in
    /// MainWindow.axaml) is a real click; "LayoutWizard" / "Settings" do what Settings ▸ Layout Wizard… / Settings… do;
    /// "TourHelp" clicks the top bar's "?" (the tour's menu); "MixSaved" shows the toast of a recording that just stopped;
    /// "Assistant:on", "Assistant:off" and "Assistant:problem" set the Settings panel's AI assistant switch;
    /// "Folders" shows the Folders panel as the App's answer to Settings ▸ Folders… does, over made-up folders and a made-up chosen recording folder
    /// (headless menus do not open as popups). The vocabulary stays honest about what this
    /// harness can actually reach today rather than pretending to be general.</summary>
    private void ClickTarget(string target, int index)
    {
        _pointerRest = null;
        if (target == "LayoutWizard")
        {
            _vm.OpenLayoutWizard();
            Dispatcher.UIThread.RunJobs();
            return;
        }
        if (target == "Settings")
        {
            // The harness has no App to say where recordings go, so the default (a made-up demo path) is published here.
            _publisher.Publish(new MixRecordingFolderChanged("/home/demo/Music", true));
            _vm.OpenSettings();
            Dispatcher.UIThread.RunJobs();
            return;
        }
        if (target.StartsWith("Assistant:", StringComparison.Ordinal))
        {
            // The AI assistant switch as the App would report it: the harness runs no MCP, so its state is published here.
            // The sound engine row too, at its default, or the Settings pictures would show it unanswered.
            _publisher.Publish(new SoundEngineChanged(false, false, false));
            _publisher.Publish(target["Assistant:".Length..] switch
            {
                "on" => new AssistantAccessChanged(true, null),
                "off" => new AssistantAccessChanged(false, null),
                _ => new AssistantAccessChanged(true, "Another open Sholto has the connection. Close it, then turn this off and on again."),
            });
            _settler.Settle();
            return;
        }
        if (target == "MixSaved")
        {
            // The toast when a recording stops: the saved file's full path and the click that opens its folder.
            _publisher.Publish(new MixRecordingStopped("/home/demo/Music/Sholto mixes/2026-12-20 21-04-33.wav", null));
            Dispatcher.UIThread.RunJobs();
            return;
        }
        if (target == "Folders")
        {
            // The question the App puts for Settings ▸ Folders… (the harness runs no lifecycle, so it is shown
            // directly): made-up folders, both there, 5 GB of stems analysed, and a chosen recording folder (the harness
            // has no App to answer, so its state is published here). Made-up demo paths, never real ones.
            _publisher.Publish(new MixRecordingFolderChanged("/home/demo/Music/Sholto mixes", false));
            _vm.Folders.Show(new FoldersNeeded(FoldersReason.Change,
                new FolderRow("/media/Data/Music", FolderRowState.Ok, null),
                new FolderRow("/media/Data/Sholto Analysis", FolderRowState.Ok, null),
                5L * 1024 * 1024 * 1024));
            Dispatcher.UIThread.RunJobs();
            return;
        }
        if (target == "SystemReport")
        {
            // A degraded boot-time probe, the usual real-world mix (beat model there, stem worker missing, ffmpeg there),
            // then the amber dot's own entry point. The catalog tools carry the installer's command, as ToolSet.Check gives them.
            var setup = "./" + ExternalToolNames.Setup;
            _publisher.Publish(new SystemCheck([
                new ToolPresence("beat-model", "beats", true, "/home/demo/.local/share/sholto/models/beat-this-final0.sbm", "just beat-model"),
                new ToolPresence(ExternalToolNames.StemWorker, "stems", false, null, setup),
                new ToolPresence(ExternalToolNames.Ffmpeg, "transcode", false, "/usr/bin/ffmpeg", setup)]).ToReported());
            // The stats card: a machine with a GPU running the stems (made-up readings).
            _publisher.Publish(new ResourcesChanged(ResourceLevel.Ok, 15, 30));
            _publisher.Publish(new GpuChanged("NVIDIA GeForce RTX 3070", 30, 1229, 8192, true));
            _vm.OpenSystemReport();
            Dispatcher.UIThread.RunJobs();
            return;
        }
        if (target.StartsWith("WindowSize:", StringComparison.Ordinal))
        {
            // Resizes the main window ("WindowSize:2560x1440"), to see how a view scales.
            var parts = target["WindowSize:".Length..].Split('x');
            _window.Width = double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            _window.Height = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            _settler.Settle();
            return;
        }
        if (target == "TourHelp")
        {
            // The top bar's "?": a real click on the button, which opens the tour's menu as F1 and Settings ▸ Tour… do.
            var help = _window.FindControl<Button>("TourHelpButton") ?? throw new InvalidOperationException("TourHelpButton not found.");
            help.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            _settler.Settle();
            return;
        }
        if (target == "Magnalock")
        {
            // The chain between the decks: a real click on it, handled by the App's own switch.
            var chain = _window.FindControl<Button>("MagnalockButton") ?? throw new InvalidOperationException("MagnalockButton not found.");
            chain.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            _settler.Settle();
            return;
        }
        if (target.StartsWith(TransitionTargetPrefix, StringComparison.Ordinal))
        {
            // A real click, so a button that is hidden, covered or disabled does nothing here either.
            Dispatcher.UIThread.RunJobs();
            var name = target[TransitionTargetPrefix.Length..];
            var button = _window.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == name && b.IsEffectivelyVisible)
                ?? throw new InvalidOperationException($"No visible transition button named {name}.");
            var at = button.TranslatePoint(new Avalonia.Point(button.Bounds.Width / 2, button.Bounds.Height / 2), _window)
                ?? throw new InvalidOperationException($"{name} is not in the window's visual tree.");
            _window.MouseMove(at);
            _window.MouseDown(at, MouseButton.Left);
            _window.MouseUp(at, MouseButton.Left);
            _settler.Settle();
            return;
        }
        if (target == "RecordMix")
        {
            // The App's state an hour into a recording (the harness's toggle handler is a no-op): the record dot
            // filled and the elapsed time showing. A made-up demo path, never a real one.
            _publisher.Publish(new MixRecordingChanged(true, new TimeSpan(1, 2, 3), "/home/demo/Music/2026-11-12 21-04-33.wav"));
            Dispatcher.UIThread.RunJobs();
            return;
        }
        if (target == "RekordboxImportDemo")
        {
            _demos.SeedRekordboxImport();
            return;
        }
        if (target == "CuePanelsDemo")
        {
            _demos.SeedCuePanels();
            return;
        }
        if (target == "AssistantCue")
        {
            _demos.SeedAssistantCue();
            return;
        }
        if (target is "CueTabHover" or "CueTab")
        {
            // Deck 1's hot-cue tab: the real pointer rests on it ("CueTabHover"), or clicks it.
            var tab = _window.GetVisualDescendants().OfType<Button>().First(b => b.Name == "Tab" && b.Classes.Contains("tab"));
            var nub = tab.TranslatePoint(new Avalonia.Point(CueTabNubX, tab.Bounds.Height / 2), _window)
                ?? throw new InvalidOperationException("The hot-cue tab is not in the window's visual tree.");
            _window.MouseMove(nub);
            _pointerRest = target == "CueTabHover" ? nub : null;
            if (target == "CueTab")
            {
                _window.MouseDown(nub, MouseButton.Left);
                _window.MouseUp(nub, MouseButton.Left);
            }
            _settler.Settle();
            return;
        }
        if (target == "MemoryDemo")
        {
            _demos.SeedMemory();
            return;
        }
        if (target == "CratePicker")
        {
            // Settings ▸ the library's Add to crate: needs a scanned library (the first row is the track), the
            // database-attached event that builds the picker, and a few made-up crates (no database behind them).
            _publisher.Publish(new LibraryDatabaseAttached(true));
            var picker = _vm.CratePicker ?? throw new InvalidOperationException("CratePicker was not built.");
            var row = _vm.Tracks.FirstOrDefault() ?? throw new InvalidOperationException("CratePicker needs a scanned library first.");
            _vm.OpenCratePickerAsync(row).GetAwaiter().GetResult();
            _settler.Settle();
            picker.Options.Clear();
            foreach (var crate in new[] { ("All Tracks", 40), ("Warmup", 5), ("Peak Time", 9), ("Closing", 7) })
                picker.Options.Add(new CratePickerOption(false, crate.Item1, 1, crate.Item2));
            picker.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            return;
        }
        if (target == "LoadAllToTrackList")
        {
            // The scanned songs into the Track List, as a first launch's All Tracks does (the harness runs no lifecycle).
            foreach (var row in _vm.Tracks.ToList())
                _core.TrackList.Handle(new LoadSongToTrackList(row.FilePath, new Origin(InterfaceIds.MainUI, "harness", "load-all")));
            _settler.Settle();
            return;
        }
        if (target.StartsWith("Header:", StringComparison.Ordinal))
        {
            // A real click on a Track List column header ("Header:Genre"), found by the column it sorts.
            Dispatcher.UIThread.RunJobs();
            var column = target["Header:".Length..];
            var header = _window.GetVisualDescendants().OfType<StackPanel>().FirstOrDefault(p => p.Tag as string == column)
                ?? throw new InvalidOperationException($"No column header sorts by {column}.");
            var at = header.TranslatePoint(new Avalonia.Point(header.Bounds.Width / 2, header.Bounds.Height / 2), _window)
                ?? throw new InvalidOperationException("The column header is not in the window's visual tree.");
            _window.MouseDown(at, MouseButton.Left);
            _window.MouseUp(at, MouseButton.Left);
            _settler.Settle();
            return;
        }
        if (target.StartsWith(StarTargetPrefix, StringComparison.Ordinal))
        {
            // A real click on a star in a Track List row ("Star:1:4" = the second row's fourth star).
            Dispatcher.UIThread.RunJobs();
            var parts = target[StarTargetPrefix.Length..].Split(':');
            var rowIndex = int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            var star = int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            var list = _window.FindControl<ListBox>("TrackList") ?? throw new InvalidOperationException("TrackList not found.");
            var rowControl = list.ContainerFromIndex(rowIndex) as Control
                ?? throw new InvalidOperationException($"Track List row {rowIndex} is not realised.");
            var stars = rowControl.GetVisualDescendants().OfType<StarRatingControl>().Single();
            var cell = stars.Bounds.Width / StarCount;
            var at = stars.TranslatePoint(new Avalonia.Point((star - 0.5) * cell, stars.Bounds.Height / 2), _window)
                ?? throw new InvalidOperationException("The stars are not in the window's visual tree.");
            _window.MouseMove(at);
            _window.MouseDown(at, MouseButton.Left);
            _window.MouseUp(at, MouseButton.Left);
            _settler.Settle();
            return;
        }
        if (target.StartsWith("SearchHeader:", StringComparison.Ordinal))
        {
            // A real click on a search results column heading ("SearchHeader:Genre").
            Dispatcher.UIThread.RunJobs();
            var column = target["SearchHeader:".Length..];
            var overlay = _window.GetVisualDescendants().OfType<Sholto.Interface.MainUI.Views.SearchOverlay>().First();
            var header = overlay.GetVisualDescendants().OfType<StackPanel>().FirstOrDefault(p => p.Tag as string == column)
                ?? throw new InvalidOperationException($"No search heading sorts by {column}.");
            var at = header.TranslatePoint(new Avalonia.Point(header.Bounds.Width / 2, header.Bounds.Height / 2), _window)
                ?? throw new InvalidOperationException("The search heading is not in the window's visual tree.");
            _window.MouseDown(at, MouseButton.Left);
            _window.MouseUp(at, MouseButton.Left);
            _settler.Settle();
            return;
        }
        if (target.StartsWith("SearchRail:", StringComparison.Ordinal))
        {
            // A real click on a crate or tag in the search rail ("SearchRail:Peak time"): it becomes the search's chip.
            Dispatcher.UIThread.RunJobs();
            var name = target["SearchRail:".Length..];
            var overlay = _window.GetVisualDescendants().OfType<Sholto.Interface.MainUI.Views.SearchOverlay>().First();
            var entry = overlay.GetVisualDescendants().OfType<ListBoxItem>().FirstOrDefault(i => i.IsEffectivelyVisible && i.DataContext switch
                {
                    Sholto.Interface.MainUI.ViewModels.Glance.GlanceRailCrate crate => crate.Name == name,
                    Sholto.Interface.MainUI.ViewModels.Glance.GlanceRailTag tag => tag.Name == name,
                    _ => false,
                })
                ?? throw new InvalidOperationException($"No crate or tag named {name} in the search rail.");
            var at = entry.TranslatePoint(new Avalonia.Point(entry.Bounds.Width / 3, entry.Bounds.Height / 2), _window)
                ?? throw new InvalidOperationException("The rail entry is not in the window's visual tree.");
            _window.MouseDown(at, MouseButton.Left);
            _window.MouseUp(at, MouseButton.Left);
            _settler.Settle();
            return;
        }
        if (target.StartsWith("SearchRailPlus:", StringComparison.Ordinal) || target == "SearchRowActions")
        {
            // A real click on the "+" beside a rail heading ("SearchRailPlus:CRATES"), or on the highlighted search row's "..." key.
            Dispatcher.UIThread.RunJobs();
            var overlay = _window.GetVisualDescendants().OfType<Sholto.Interface.MainUI.Views.SearchOverlay>().First();
            var title = target.StartsWith("SearchRailPlus:", StringComparison.Ordinal) ? target["SearchRailPlus:".Length..] : null;
            var button = overlay.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => title is not null
                    ? b.Classes.Contains("railplus") && b.DataContext is Sholto.Interface.MainUI.ViewModels.Glance.GlanceRailHeader h && h.Title == title
                    : b.Classes.Contains("more") && b.IsEffectivelyVisible)
                ?? throw new InvalidOperationException($"No visible button for {target} in the search overlay.");
            var at = button.TranslatePoint(new Avalonia.Point(button.Bounds.Width / 2, button.Bounds.Height / 2), _window)
                ?? throw new InvalidOperationException("The button is not in the window's visual tree.");
            _window.MouseDown(at, MouseButton.Left);
            _window.MouseUp(at, MouseButton.Left);
            _settler.Settle();
            return;
        }
        if (target.StartsWith(TourCardPrefix, StringComparison.Ordinal))
        {
            _tour.ClickCard(target[TourCardPrefix.Length..]);
            return;
        }
        if (target == "SetLists")
        {
            (_setLists ?? throw new InvalidOperationException("Set lists are off: run with SHOLTO_HARNESS_SETLISTS=1.")).Announce(
                [_core.Decks.Deck1.LoadedTrack?.FilePath, _core.Decks.Deck2.LoadedTrack?.FilePath]);
            _settler.Settle();
            return;
        }
        if (target.StartsWith(SetPlayTargetPrefix, StringComparison.Ordinal))
        {
            // "SetPlay:Armed", or with a reason "SetPlay:ByHand/TookOver".
            var parts = target[SetPlayTargetPrefix.Length..].Split('/');
            var bars = (_setLists ?? throw new InvalidOperationException("Set lists are off: run with SHOLTO_HARNESS_SETLISTS=1."))
                .Play(Enum.Parse<SetPlayStage>(parts[0]), parts.Length > 1 ? Enum.Parse<SetPlayReason>(parts[1]) : SetPlayReason.None,
                    _core.Decks.Deck1.LoadedTrack?.FilePath, _core.Decks.Deck2.LoadedTrack?.FilePath);
            SeekToBar(_core.Decks.Deck1, bars.Deck1);
            SeekToBar(_core.Decks.Deck2, bars.Deck2);
            _settler.Settle();
            return;
        }
        if (target.StartsWith(NamedTargetPrefix, StringComparison.Ordinal))
        {
            ClickNamed(target[NamedTargetPrefix.Length..], index);
            return;
        }
        if (target.StartsWith(TourTargetPrefix, StringComparison.Ordinal))
        {
            _tour.Click(target[TourTargetPrefix.Length..], target);
            return;
        }
        if (target == "FaceplateButton")
        {
            Dispatcher.UIThread.RunJobs();
            var button = _window.FindControl<Button>("FaceplateButton")
                ?? throw new InvalidOperationException("FaceplateButton not found in MainWindow's visual tree.");
            var at = button.TranslatePoint(new Avalonia.Point(button.Bounds.Width / 2, button.Bounds.Height / 2), _window)
                ?? throw new InvalidOperationException("FaceplateButton is not in the window's visual tree.");
            _window.MouseDown(at, MouseButton.Left);
            _window.MouseUp(at, MouseButton.Left);
            // A person's pointer does not stay on the button: park it mid-window, or the icon counts as "found" the
            // moment the guide shrinks back under it and the hint ends at once.
            _window.MouseMove(new Avalonia.Point(_window.Bounds.Width / 2, _window.Bounds.Height / 2));
            Dispatcher.UIThread.RunJobs();
            return;
        }
        if (target != "TrackList")
            throw new NotSupportedException(
                $"click target \"{target}\" isn't wired — only \"TrackList\", \"FaceplateButton\", \"LayoutWizard\", \"Settings\", \"Assistant:on|off|problem\", \"Folders\", \"SystemReport\", \"RecordMix\", \"Magnalock\", \"Transition:…\", \"RekordboxImportDemo\", \"MemoryDemo\", \"AssistantCue\", \"SetLists\", \"SetPlay:…\", \"Named:…\", \"Tutorial:…\" and \"TourCard:…\" are.");

        Dispatcher.UIThread.RunJobs();
        var listBox = _window.FindControl<ListBox>("TrackList")
            ?? throw new InvalidOperationException("TrackList control not found in MainWindow's visual tree.");
        if (listBox.ContainerFromIndex(index) is not Control container)
            throw new InvalidOperationException($"TrackList has no row at index {index} (does the scenario load a library first?).");

        var center = new Avalonia.Point(container.Bounds.Width / 2, container.Bounds.Height / 2);
        var pointInWindow = container.TranslatePoint(center, _window) ?? center;

        _window.MouseDown(pointInWindow, MouseButton.Left);
        _window.MouseUp(pointInWindow, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Moves a loaded, analysed deck to this bar; any other is left alone.</summary>
    private void SeekToBar(IDeckSession deck, int bar)
    {
        if (deck.SectionGrid is { BarPeriodSec: > 0 } grid)
            deck.Transport.SeekRelative(grid.FirstDownbeatSec + bar * grid.BarPeriodSec - deck.PlaybackSeconds);
    }

    private void ClickNamed(string name, int index)
    {
        _settler.Settle();
        var control = _window.GetVisualDescendants().OfType<Control>().Where(c => c.Name == name && c.IsEffectivelyVisible).ElementAtOrDefault(index)
            ?? throw new InvalidOperationException($"No visible control {index} named {name}.");
        var at = control.TranslatePoint(new Avalonia.Point(control.Bounds.Width / 2, control.Bounds.Height / 2), _window)
            ?? throw new InvalidOperationException($"{name} is not in the window's visual tree.");
        _window.MouseMove(at);
        _window.MouseDown(at, MouseButton.Left);
        _window.MouseUp(at, MouseButton.Left);
        _settler.Settle();
    }

    /// <summary>Lets background work settle, renders one frame and writes it as a PNG. Requires the
    /// headless app to have been started with <c>UseHeadlessDrawing = false</c> (see
    /// <see cref="BenchHeadlessApp"/>) — otherwise <c>CaptureRenderedFrame</c> returns null. At a
    /// <paramref name="scale"/> other than 1 the window is first switched to that render scaling (see
    /// <see cref="SetRenderScaling"/>), so the real compositor lays out and draws at that many pixels
    /// per window pixel — text, waveforms and all — exactly as on a HiDPI screen.</summary>
    public AppearanceCapture Screenshot(string outPath, double scale = 1, int settleMs = SettleMs)
    {
        if (scale != 1) SetRenderScaling(scale);
        try
        {
            if (_pointerRest is { } rest) _window.MouseMove(rest);
            _settler.Settle(settleMs);
            using var frame = _window.CaptureRenderedFrame()
                ?? throw new InvalidOperationException(
                    "CaptureRenderedFrame returned null — headless drawing must be disabled (UseHeadlessDrawing = false) to get real pixels.");

            string fullPath = Path.GetFullPath(outPath);
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            using (var fs = File.Create(fullPath))
                frame.Save(fs);

            return new AppearanceCapture
            {
                Path = fullPath,
                Width = frame.PixelSize.Width,
                Height = frame.PixelSize.Height,
                FileSizeBytes = new FileInfo(fullPath).Length,
                IsBlank = IsBlank(frame),
            };
        }
        finally
        {
            if (scale != 1) SetRenderScaling(1);
        }
    }

    /// <summary>Renders <paramref name="frames"/> full frames of the window as it stands and writes the mean and worst
    /// time per frame to stderr: the cost of whatever is on screen (a modal's blur, say), measured on the real
    /// renderer. Headless software rendering, so read it as a before/after comparison, not an absolute.</summary>
    private void FrameTime(int frames)
    {
        _settler.Settle();
        using (_window.CaptureRenderedFrame()) { }   // warm-up: first frame builds caches
        var times = new List<double>(frames);
        for (var i = 0; i < frames; i++)
        {
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            _window.InvalidateVisual();
            using var frame = _window.CaptureRenderedFrame();
            times.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        times.Sort();
        Console.Error.WriteLine($"frametime frames={frames} mean={times.Average():F2}ms median={times[frames / 2]:F2}ms max={times[^1]:F2}ms");
    }

    /// <summary>Avalonia.Headless fixes a window's render scaling at 1 and has no option for it, so this
    /// sets the headless window's <c>RenderScaling</c> and raises its <c>ScalingChanged</c> the way a
    /// real platform window does when it moves to a HiDPI screen. Reflection over Avalonia.Headless
    /// internals (12.2.x): a dev-tool workaround that throws, rather than silently capturing at 1x,
    /// if a future Avalonia renames them. (<c>RenderTargetBitmap</c> was tried first: it misplaces the
    /// text inside the library's key chips.)</summary>
    private void SetRenderScaling(double scale)
    {
        var impl = _window.PlatformImpl
            ?? throw new InvalidOperationException("the window has no platform implementation");
        var type = impl.GetType();
        var field = type.GetField("<RenderScaling>k__BackingField",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?? throw new NotSupportedException($"{type.Name} has no RenderScaling backing field; cannot capture at scale {scale}");
        field.SetValue(impl, scale);
        var changed = type.GetProperty("ScalingChanged")?.GetValue(impl) as Action<double>;
        changed?.Invoke(scale);
        Dispatcher.UIThread.RunJobs();
    }

    private unsafe bool IsBlank(Avalonia.Media.Imaging.Bitmap frame)
    {
        int stride = frame.PixelSize.Width * 4;
        int byteCount = stride * frame.PixelSize.Height;
        if (byteCount == 0) return true;
        var buffer = new byte[byteCount];
        fixed (byte* p = buffer)
            frame.CopyPixels(new PixelRect(frame.PixelSize), (IntPtr)p, byteCount, stride);
        byte first = buffer[0];
        for (int i = 1; i < buffer.Length; i++)
            if (buffer[i] != first) return false;
        return true;
    }
}
