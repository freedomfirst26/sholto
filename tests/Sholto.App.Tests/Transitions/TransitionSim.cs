using Sholto.App.Analysis.Analyzers;
using Sholto.App.Decks;
using Sholto.App.Transitions;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Two analysed decks for the phrase transition tests: deck A (deck 0) and deck B (deck 1), both loaded,
/// each with a 4/4 grid and phrase lines every 8 bars from its phase bar, on a settable clock. Positions are set
/// in bars; <see cref="Step"/> advances every playing deck at its effective tempo, as
/// <see cref="MagnetSim"/> does.</summary>
internal sealed class TransitionSim
{
    /// <summary>Where the first downbeat sits in each track.</summary>
    public const double FirstDownbeatSec = 0.5;

    /// <summary>How long each track is, in bars from its first downbeat.</summary>
    public const int TrackBars = 70;

    private const int SampleRate = 48000;
    private const int SamplesPerPeak = 1024;

    private readonly ScriptedPorts[] _ports = new ScriptedPorts[2];

    public TransitionSim(double bpmA = 124, double bpmB = 124, int phaseBarA = 0, int phaseBarB = 0)
    {
        Decks = new MagnetSimDecks(Create(0, phaseBarA), Create(1, phaseBarB));
        SetGrid(0, bpmA, FirstDownbeatSec);
        SetGrid(1, bpmB, FirstDownbeatSec);
        Bars = new DeckBars(Decks);
        Lines = new PhraseLines(Decks);
    }

    /// <summary>Deck A's ports, to script its playhead and transport.</summary>
    public ScriptedPorts PortsA => _ports[0];

    /// <summary>Deck B's ports.</summary>
    public ScriptedPorts PortsB => _ports[1];

    public IDecks Decks { get; }

    public IDeckBars Bars { get; }

    public IPhraseLines Lines { get; }

    public SettableFrameClock Clock { get; } = new();

    /// <summary>Put deck A on <paramref name="bar"/>, playing unless told otherwise.</summary>
    public void PlaceA(double bar, bool playing = true) => Place(0, bar, playing);

    /// <summary>Cue deck B on <paramref name="bar"/>, paused.</summary>
    public void PlaceB(double bar) => Place(1, bar, false);

    /// <summary>Replace a deck's grid: <paramref name="bpm"/> 0 leaves the deck analysed but gridless.</summary>
    public void SetGrid(int deck, double bpm, double firstDownbeatSec)
    {
        double beat = bpm > 0 ? 60.0 / bpm : 0;
        int beats = TrackBars * 4;
        var beatTimes = bpm > 0 ? Enumerable.Range(0, beats).Select(i => firstDownbeatSec + i * beat).ToArray() : [];
        var downbeats = bpm > 0 ? Enumerable.Range(0, TrackBars).Select(i => firstDownbeatSec + i * 4 * beat).ToArray() : [];
        double seconds = FirstDownbeatSec + TrackBars * 4 * (60.0 / 124) + 1;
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
    }

    public void Run(double seconds)
    {
        for (double t = 0; t < seconds; t += 0.016) Step();
    }

    private IDeckSession Create(int deck, int phaseBar)
    {
        var ports = new ScriptedPorts(new TestDeckFactory().Create());
        ports.ScriptedLoading.IsLoaded = true;
        _ports[deck] = ports;
        var session = new DeckSessionFactory(new FixedDeckFactory(ports), new FixedPhaseSectionAnalyzer(phaseBar), Clock,
            new ImmediateAppThread(), new DataBus(new ThrowingFailureSink()), new RecordingLogFactory()).Create(deck);
        session.SetTempoRange(0.16);
        return session;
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
        double rate = s.EffectiveBpm / s.SourceBpm;
        _ports[deck].ScriptedPlayhead.PositionFrames += (long)Math.Round(ms / 1000 * rate * SampleRate);
    }
}
