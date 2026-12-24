using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Stems;
using Sholto.App.Decks;
using Sholto.App.Dsp;
using Sholto.App.Library;
using Sholto.App.Loading;
using Sholto.App.Performance;
using Sholto.Data.Appearance;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.TestSupport.Decks;
using Sholto.TestSupport.Diagnostics;
using Sholto.TestSupport.Tools;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests;

/// <summary>Two real decks under real deck sessions, the real CUE button (<see cref="IDeckCuePoint"/>), the real
/// PLAY requests and the real performance buckets (<see cref="MagnetSnap"/> or none) on a manual clock, rendered one
/// callback buffer at a time as <see cref="LoopNudgeRig"/> does, but with a different track on each deck: deck 1
/// (index 0) carries a <see cref="Bpm1"/> track, deck 2 (index 1) a <see cref="Bpm2"/> one. Every rendered frame
/// records deck 1's effective BPM, so a test can ask whether it ever moved.</summary>
internal sealed class CueJuggleRig : IDisposable
{
    public const int Rate = 48000;
    public const double Bpm1 = 174;
    public const double Bpm2 = 172;
    private const double FirstBeatSec = 0.05;
    private const double TrackSeconds = 60;
    public const int BufferFrames = 512;

    private readonly MiniAudioEngine _engine = new();
    private readonly RecordingPlaybackProviderFactory _providers1 = new();
    private readonly RecordingPlaybackProviderFactory _providers2 = new();
    private readonly float[] _buffer = new float[BufferFrames * 2];
    private readonly Origin _origin = new(InterfaceIds.Controller, "deck.jog", "jog.turn");

    public CueJuggleRig(bool withMagnet)
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var appThread = new ImmediateAppThread();
        var logs = new RecordingLogFactory();
        var sections = new PhraseSectionAnalyzer(new BarFeatureExtractor(new PhraseSectionOptions()),
            new PhraseSectionLabeler(new PhraseSectionOptions()), new PhraseSectionOptions());
        var ports1 = new TestDeckFactory(_providers1).Create();
        var ports2 = new TestDeckFactory(_providers2).Create();
        Deck1 = (Deck)ports1.Tempo;
        Deck2 = (Deck)ports2.Tempo;
        var session1 = new DeckSessionFactory(new FixedDeckFactory(ports1), sections, Clock, appThread, bus, logs, new NullAudioCallbackStamp()).Create(0);
        var session2 = new DeckSessionFactory(new FixedDeckFactory(ports2), sections, Clock, appThread, bus, logs, new NullAudioCallbackStamp()).Create(1);
        Core = new CoreFactory(
            new TrackScanner(new FileRatingScale()), new NullKeyAnalysisStore(),
            new StemFilePresence(_ => Path.Combine(Path.GetTempPath(), "sholto-tests-no-stems"), new StemManifestFile()),
            new AnalysisReporter(new[] { AnalysisSteps.Beats }), new KeyAnalyzer(Options.Create(new KeyAnalysisOptions())),
            new AudioFileDecoder([]), new EqualPowerCrossfade(), appThread, bus, Clock, new UnavailableStemSeparator(),
            Options.Create(new LoadOptions()), Options.Create(new HotCueOptions()), logs,
            Options.Create(new Sholto.App.Decks.Loops.ManualLoopOptions()), Options.Create(new Sholto.App.Decks.MemoryCues.MemoryCueOptions()),
            Options.Create(new Sholto.App.Browsing.Rekordbox.RekordboxImportOptions()), Options.Create(new Sholto.App.Decks.AutoGainOptions()), Options.Create(new Sholto.App.Decks.MagnetismOptions()),
            new Sholto.App.Analysis.Pooling.BufferPool<float>(Options.Create(new Sholto.App.Analysis.Pooling.BufferPoolOptions())),
            setListOptions: null, Microsoft.Extensions.Options.Options.Create(new Sholto.App.Transitions.TransitionOptions()), new SectionLayoutFactory(sections, logs.Create("Deck")), new BarFeatureExtractor(new PhraseSectionOptions()), TimeProvider.System).Build(session1, session2);

        var scratchOptions = Options.Create(new ScratchOptions());
        var recency = new JogRecency(Clock, scratchOptions);
        var seek = new JogSeek(Core.Decks, recency);
        var scratch = new ScratchEngine(Core.Decks, Core.Playback, recency, Clock, scratchOptions, logs.Create("scratch"));
        Magnet = withMagnet
            ? new MagnetSnapFactory().Create(Core.Decks, recency, new BeatPositionReader(), Clock, Options.Create(new MagnetismOptions()),
                logs.Create("Magnet"), new BarPhaseError(), Core.Magnalock)
            : new NoMagnet();
        Platter = new Platter(Core.Decks, scratch, seek, recency, scratchOptions, Core.ManualLoop);
        new PerformanceTick(Clock, Core.Decks, Magnet, seek, scratch).Start();

        var format = new AudioFormat { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };
        Load(session1, Deck1, format, 1, Bpm1);
        Load(session2, Deck2, format, 2, Bpm2);
        Stems1 = _providers1.LastStems!;
        Stems2 = _providers2.LastStems!;
    }

    public ManualFrameClock Clock { get; } = new(new DateTime(2026, 12, 20, 4, 35, 0, DateTimeKind.Utc));
    public CoreStack Core { get; }
    public Deck Deck1 { get; }
    public Deck Deck2 { get; }
    public StemMixDataProvider Stems1 { get; }
    public StemMixDataProvider Stems2 { get; }
    public IMagnetSnap Magnet { get; }
    public Platter Platter { get; }
    public IDeckSession Session1 => Core.Decks.Deck1;
    public IDeckSession Session2 => Core.Decks.Deck2;

    /// <summary>Deck 1's effective BPM furthest from <see cref="Bpm1"/> seen on any rendered frame.</summary>
    public double WorstDeck1Bpm { get; private set; } = Bpm1;

    /// <summary>When (rig seconds) deck 1's tempo first left <see cref="Bpm1"/>, or NaN.</summary>
    public double FirstDeck1Change { get; private set; } = double.NaN;

    public double Seconds { get; private set; }

    /// <summary>Deck 1 cued at <paramref name="seconds"/> and playing; deck 2 stays paused at its start.</summary>
    public void StartDeck1(double seconds)
    {
        Deck1.SeekRelative(seconds);
        Render(BufferFrames / (double)Rate);   // the cue lands (seeks apply on the next callback)
        Core.Playback.OnPlayPressed(0);
    }

    /// <summary>Plays <paramref name="seconds"/> of audio, one callback buffer and one frame at a time.</summary>
    public void Render(double seconds)
    {
        int buffers = (int)Math.Ceiling(seconds * Rate / BufferFrames);
        for (int i = 0; i < buffers; i++) RenderBuffer();
    }

    /// <summary>Renders until deck 1's playhead has just crossed its next downbeat: "in time" with the playing deck.</summary>
    public void RenderToDeck1Downbeat()
    {
        double bar = 4 * 60.0 / Bpm1;
        double now = Deck1.PositionFrames / (double)Rate;
        double next = FirstBeatSec + Math.Ceiling((now - FirstBeatSec) / bar + 1e-9) * bar;
        while (Deck1.PositionFrames / (double)Rate < next) RenderBuffer();
    }

    /// <summary>The side ring of <paramref name="deck"/> turned <paramref name="ticks"/>: the pitch bend of a playing deck.</summary>
    public void SideRing(int deck, int ticks)
    {
        for (int i = 0; i < Math.Abs(ticks); i++)
        {
            Platter.Handle(new TurnPlatter(deck, Math.Sign(ticks), PlatterSurface.SideRing, false, _origin));
            RenderBuffer();
        }
    }

    /// <summary>Hand on <paramref name="deck"/>'s top platter, turned <paramref name="ticks"/>, lifted.</summary>
    public void TouchTurnLift(int deck, int ticks)
    {
        Platter.Handle(new TouchPlatter(deck, true, false, _origin));
        for (int i = 0; i < Math.Abs(ticks); i++)
        {
            Platter.Handle(new TurnPlatter(deck, Math.Sign(ticks), PlatterSurface.Top, false, _origin));
            RenderBuffer();
        }
        Platter.Handle(new TouchPlatter(deck, false, false, _origin));
    }

    public void Dispose() => _engine.Dispose();

    private void RenderBuffer()
    {
        // A paused SoundPlayer does not pull from its provider.
        if (Deck1.IsPlaying) Stems1.ReadBytes(_buffer);
        if (Deck2.IsPlaying) Stems2.ReadBytes(_buffer);
        Clock.Advance(TimeSpan.FromSeconds(BufferFrames / (double)Rate));
        Clock.Tick();
        Seconds += BufferFrames / (double)Rate;
        double bpm = Session1.EffectiveBpm;
        if (Math.Abs(bpm - Bpm1) > Math.Abs(WorstDeck1Bpm - Bpm1)) WorstDeck1Bpm = bpm;
        if (bpm != Bpm1 && double.IsNaN(FirstDeck1Change)) FirstDeck1Change = Seconds;
    }

    private void Load(IDeckSession session, Deck deck, AudioFormat format, int seed, double bpm)
    {
        int samples = (int)(TrackSeconds * Rate) * 2;
        var rng = new Random(seed);
        float[] Stem()
        {
            var s = new float[samples];
            for (int i = 0; i < s.Length; i++) s[i] = (float)(rng.NextDouble() - 0.5) * 0.25f;
            return s;
        }
        deck.AttachEngine(_engine, format);
        session.LoadTrack(new Track($"cue-juggle-{seed}.wav", "Cue juggle", "Test", TimeSpan.FromSeconds(TrackSeconds)),
            $"cue-juggle-{seed}.wav", Stem());
        var stems = new StemSamples(Stem(), Stem(), Stem(), Stem());
        deck.Loading.SwitchToStemMode(deck.Loading.BuildStemProvider(stems), stems);
        double beat = 60.0 / bpm;
        var beats = Enumerable.Range(0, (int)((TrackSeconds - FirstBeatSec) / beat)).Select(i => FirstBeatSec + i * beat).ToArray();
        deck.Analysis.Set(new BasicAnalysis(
            new WaveformPeaks(Min: [-0.5f], Max: [0.5f], Low: [0.1f], Mid: [0.2f], High: [0.3f], SamplesPerPeak: 1024, SampleRate: Rate),
            bpm, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        session.SyncPlayPosition();
    }
}
