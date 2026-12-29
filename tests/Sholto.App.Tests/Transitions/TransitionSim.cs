using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Stems;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Performance;
using Sholto.App.Tests.Performance;
using Sholto.App.Transitions;
using Sholto.Data.Appearance;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>Two analysed decks for the phrase transition tests: deck A (deck 0) and deck B (deck 1), both loaded,
/// each with a 4/4 grid and phrase lines every 8 bars from its phase bar, on a settable clock. Positions are set
/// in bars; <see cref="Step"/> advances every playing deck at its effective tempo, as
/// <see cref="MagnetSim"/> does, then runs one frame of the magnet, the decks' sync and the conductor, in the
/// app's frame order. Every seek moves the scripted playhead and is recorded in <see cref="Seeks"/>.</summary>
internal sealed class TransitionSim
{
    /// <summary>Where the first downbeat sits in each track.</summary>
    public const double FirstDownbeatSec = 0.5;

    /// <summary>How long each track is by default, in bars from its first downbeat.</summary>
    public const int TrackBars = 70;

    private const int SampleRate = 48000;
    private const int SamplesPerPeak = 1024;

    private readonly ScriptedPorts[] _ports = new ScriptedPorts[2];
    private readonly SettableLooping[] _loops = new SettableLooping[2];
    private readonly RememberingEffects[] _effects = new RememberingEffects[2];
    private readonly SpyStemControl[] _stems = [new(), new()];
    private readonly RecordingHandler<TransitionChanged> _events = new();
    private readonly Origin _origin = new(InterfaceIds.Bench, "test", "queue");

    /// <summary>Every line the conductor logged.</summary>
    public RecordingLogFactory Logs { get; } = new();
    private readonly int _trackBars;
    private int _tracks;

    /// <param name="endsA">Where deck A's sections end, in bars; the first starts at bar 0. Null: its sections are unknown.</param>
    /// <param name="endsB">The same for deck B.</param>
    public TransitionSim(double bpmA = 124, double bpmB = 124, int phaseBarA = 0, int phaseBarB = 0, int[]? endsA = null, int[]? endsB = null, int trackBars = TrackBars)
    {
        _trackBars = trackBars;
        Decks = new MagnetSimDecks(Create(0, phaseBarA, endsA ?? []), Create(1, phaseBarB, endsB ?? []));
        SetGrid(0, bpmA, FirstDownbeatSec);
        SetGrid(1, bpmB, FirstDownbeatSec);
        Bars = new DeckBars(Decks);
        var options = Options.Create(Transition);
        Lines = new PhraseLines(Decks, options);
        Recency = new JogRecency(Clock, Options.Create(new ScratchOptions()));
        Magnet = new MagnetSnapFactory().Create(Decks, Recency, new BeatPositionReader(), Clock, Options.Create(new MagnetismOptions()),
            new RecordingLogFactory().Create("Magnet"), new BarPhaseError(), Magnalock);
        var bus = Bus;
        bus.Subscribe(_events);
        bus.Subscribe(SettingsEvents);
        Settings = new TransitionSettingsStore(new TransitionSettingsFactory(options), bus);
        var stems = new TransitionStems(Decks, Settings, new StemTouchWatcher(Decks, options), options);
        Conductor = new TransitionConductor(Decks, Bars, new TransitionPlanFactory(Decks, Bars, Lines, options), PlannedJoins,
            new TransitionLengths(Decks, new AutoLength(options)), stems, Settings, Magnet, new TakeOverWatch(Decks, Recency, Clock, options),
            new TransitionChangedFactory(Bars, options), Clock, bus, options, Logs.Create("Transition"));
        Conductor.Start();
    }

    /// <summary>Deck A's ports, to script its playhead and transport.</summary>
    public ScriptedPorts PortsA => _ports[0];

    /// <summary>Deck B's ports.</summary>
    public ScriptedPorts PortsB => _ports[1];

    /// <summary>Where the conductor publishes.</summary>
    public DataBus Bus { get; } = new(new ThrowingFailureSink());

    /// <summary>Where a followed set would leave its next join.</summary>
    public IPlannedJoins PlannedJoins { get; } = new PlannedJoins();

    public IDecks Decks { get; }

    public IDeckBars Bars { get; }

    public IPhraseLines Lines { get; }

    public SettableFrameClock Clock { get; } = new();

    public TransitionOptions Transition { get; } = new();

    public JogRecency Recency { get; }

    public IMagnalockSwitch Magnalock { get; } = new MagnalockSwitch(new DataBus(new ThrowingFailureSink()), Options.Create(new MagnetismOptions()));

    public IMagnetSnap Magnet { get; }

    public ITransitionConductor Conductor { get; }

    public ITransitionSettingsStore Settings { get; }

    public RecordingHandler<TransitionSettingsChanged> SettingsEvents { get; } = new();

    /// <summary>How often anything set <paramref name="deck"/>'s EQ or filter (0 = A).</summary>
    public int EqAndFilterWrites(int deck) => _effects[deck].EqAndFilterWrites;

    /// <summary>The transition's stem caps on <paramref name="deck"/>: drums, vocals, instrumental.</summary>
    public double[] StemCaps(int deck) => _stems[deck].Caps;

    /// <summary><paramref name="deck"/>'s stem switches, as its pads show them: drums, vocals, instrumental.</summary>
    public bool[] StemsOn(int deck)
    {
        var session = Decks.DeckFor(deck);
        return [session.DrumsActive, session.VocalsActive, session.InstrumentalActive];
    }

    /// <summary><paramref name="deck"/>'s stems are ready.</summary>
    public void GiveStems(int deck) => _ports[deck].ScriptedLoading.Analysis.Set(new StemPaths("/stems"));

    /// <summary>What a press of the stem pad does.</summary>
    public void PressStemPad(int deck, int group)
    {
        var session = Decks.DeckFor(deck);
        session.SwitchStem(group, !session.IsStemActive(group));
    }

    /// <summary>Every relative seek so far: the deck (0 = A) and its seconds.</summary>
    public List<(int Deck, double Seconds)> Seeks { get; } = [];

    /// <summary>Every <see cref="TransitionChanged"/> the conductor published.</summary>
    public IReadOnlyList<TransitionChanged> Events => _events.Received;

    /// <summary>The last <see cref="TransitionChanged"/>.</summary>
    public TransitionChanged Last => _events.Received[^1];

    /// <summary>Deck A's session.</summary>
    public IDeckSession A => Decks.Deck1;

    /// <summary>Deck B's session.</summary>
    public IDeckSession B => Decks.Deck2;

    /// <summary>Press SHIFT + PLAY on deck B.</summary>
    public void Queue() => Conductor.Handle(new QueueTransition(1, _origin));

    /// <summary>A jog tick on <paramref name="deck"/> (0 = A), now.</summary>
    public void Jog(int deck) => Recency.MarkJogged(deck);

    /// <summary>Load another track onto <paramref name="deck"/>, keeping its analysis.</summary>
    public void LoadAnotherTrack(int deck) => Load(Decks.DeckFor(deck));

    /// <summary>Engage a one-bar loop on <paramref name="deck"/> (0 = A) at its playhead.</summary>
    public void Loop(int deck)
    {
        double now = Decks.DeckFor(deck).PlaybackSeconds;
        _loops[deck].EngageLoop(now, now + Decks.DeckFor(deck).SectionGrid.BarPeriodSec, 4);
    }

    /// <summary>Move <paramref name="deck"/>'s playhead by <paramref name="bars"/> bars, as a beat jump does.</summary>
    public void Jump(int deck, double bars) =>
        Decks.DeckFor(deck).Transport.SeekRelative(bars * Decks.DeckFor(deck).SectionGrid.BarPeriodSec);

    /// <summary>Put deck A on <paramref name="bar"/>, playing unless told otherwise.</summary>
    public void PlaceA(double bar, bool playing = true) => Place(0, bar, playing);

    /// <summary>Cue deck B on <paramref name="bar"/>, paused.</summary>
    public void PlaceB(double bar) => Place(1, bar, false);

    /// <summary>Replace a deck's grid: <paramref name="bpm"/> 0 leaves the deck analysed but gridless.</summary>
    public void SetGrid(int deck, double bpm, double firstDownbeatSec)
    {
        double beat = bpm > 0 ? 60.0 / bpm : 0;
        int beats = _trackBars * 4;
        var beatTimes = bpm > 0 ? Enumerable.Range(0, beats).Select(i => firstDownbeatSec + i * beat).ToArray() : [];
        var downbeats = bpm > 0 ? Enumerable.Range(0, _trackBars).Select(i => firstDownbeatSec + i * 4 * beat).ToArray() : [];
        double seconds = FirstDownbeatSec + _trackBars * 4 * (60.0 / 124) + 1;
        int peaks = (int)Math.Ceiling(seconds * SampleRate / SamplesPerPeak);
        var flat = new float[peaks];
        _ports[deck].ScriptedLoading.Analysis.Set(new BasicAnalysis(
            new WaveformPeaks(Min: flat, Max: flat, Low: flat, Mid: flat, High: flat, SamplesPerPeak: SamplesPerPeak, SampleRate: SampleRate),
            Bpm: bpm, BeatTimes: beatTimes, DownbeatTimes: downbeats));
    }

    public void Step(double ms = 16)
    {
        Clock.Now += TimeSpan.FromMilliseconds(ms);
        Advance(0, ms);
        Advance(1, ms);
        Magnet.Update();
        A.SyncPlayPosition();
        B.SyncPlayPosition();
        Conductor.OnFrame(Clock.Now);
    }

    /// <summary>Step until deck A reaches <paramref name="bar"/> or stops.</summary>
    public void RunUntilA(double bar)
    {
        while (Bars.Bar(0) < bar && A.Loading.IsPlaying) Step();
    }

    public void Run(double seconds)
    {
        for (double t = 0; t < seconds; t += 0.016) Step();
    }

    private IDeckSession Create(int deck, int phaseBar, int[] sectionEnds)
    {
        var loopable = new LoopablePorts(new TestDeckFactory().Create());
        _loops[deck] = loopable.SettableLooping;
        _effects[deck] = new RememberingEffects(loopable.Effects);
        var ports = new ScriptedPorts(loopable, effects: _effects[deck], stems: _stems[deck]);
        ports.ScriptedLoading.IsLoaded = true;
        _ports[deck] = ports;
        ports.Spy.OnSeek = s =>
        {
            ports.ScriptedPlayhead.PositionFrames = Math.Max(0, ports.ScriptedPlayhead.PositionFrames + (long)Math.Round(s * SampleRate));
            Seeks.Add((deck, s));
        };
        var session = new DeckSessionFactory(new FixedDeckFactory(ports), new FixedPhaseSectionAnalyzer(phaseBar, Sections(sectionEnds)), Clock,
            new ImmediateAppThread(), new DataBus(new ThrowingFailureSink()), new RecordingLogFactory(), new NullAudioCallbackStamp()).Create(deck);
        session.SetTempoRange(0.16);
        Load(session);
        return session;
    }

    private SongSection[] Sections(int[] ends) =>
        [.. ends.Select((end, i) => new SongSection(SectionKind.Section, i == 0 ? 0 : ends[i - 1], end - (i == 0 ? 0 : ends[i - 1])))];

    private void Load(IDeckSession session)
    {
        _tracks++;
        var path = $"/music/sim{_tracks}.mp3";
        session.LoadTrack(new Track(path, $"Sim {_tracks}", "Sim", TimeSpan.FromMinutes(3)), path, []);
    }

    private void Place(int deck, double bar, bool playing)
    {
        var ports = _ports[deck];
        ports.ScriptedPlayhead.PositionFrames = (long)Math.Round(Bars.Seconds(deck, bar) * SampleRate);
        if (playing) ports.Spy.Play(); else ports.Spy.Pause();
        Decks.DeckFor(deck).SyncPlayPosition();
    }

    private void Advance(int deck, double ms)
    {
        var s = Decks.DeckFor(deck);
        if (!_ports[deck].ScriptedLoading.IsPlaying) return;
        double rate = s.Tempo.PlaybackSpeed;
        _ports[deck].ScriptedPlayhead.PositionFrames += (long)Math.Round(ms / 1000 * rate * SampleRate);
    }
}
