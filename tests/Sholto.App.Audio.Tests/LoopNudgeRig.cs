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

/// <summary>Two real decks (<see cref="Deck"/> from <see cref="TestDeckFactory"/>, stems loaded, so beat loops
/// work) under real deck sessions and the real performance buckets (<see cref="Platter"/>, <see cref="ScratchEngine"/>,
/// <see cref="JogSeek"/>, <see cref="MagnetSnap"/> or none, <see cref="PerformanceTick"/>) on a manual clock. The
/// audio callback is played by <see cref="Render"/>: each playing deck's stem provider is read one buffer at a time,
/// then the clock advances by that buffer and ticks, as the app's frame does. Both decks carry the same 175 BPM
/// track; deck 1 (index 0) only plays, deck 2 (index 1) is the one looped, paused and nudged.</summary>
internal sealed class LoopNudgeRig : IDisposable
{
    public const int Rate = 48000;
    public const double Bpm = 175;
    private const double FirstBeatSec = 0.05;
    private const double TrackSeconds = 40;
    public const int BufferFrames = 512;

    private readonly MiniAudioEngine _engine = new();
    private readonly RecordingPlaybackProviderFactory _providers1 = new();
    private readonly RecordingPlaybackProviderFactory _providers2 = new();
    private readonly float[] _buffer = new float[BufferFrames * 2];

    public LoopNudgeRig(bool withMagnet)
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var appThread = new ImmediateAppThread();
        var logs = Logs;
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
        Recency = new JogRecency(Clock, scratchOptions);
        var seek = new JogSeek(Core.Decks, Recency);
        Scratch = new ScratchEngine(Core.Decks, Core.Playback, Recency, Clock, scratchOptions, logs.Create("scratch"));
        Magnet = withMagnet
            ? new MagnetSnapFactory().Create(Core.Decks, Recency, new BeatPositionReader(), Clock, Options.Create(new MagnetismOptions()),
                logs.Create("Magnet"), new BarPhaseError(), Core.Magnalock)
            : new NoMagnet();
        Platter = new Platter(Core.Decks, Scratch, seek, Recency, scratchOptions, Core.ManualLoop);
        new PerformanceTick(Clock, Core.Decks, Magnet, seek, Scratch).Start();

        var format = new AudioFormat { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };
        Load(session1, Deck1, format, 1);
        Load(session2, Deck2, format, 2);
        Stems1 = _providers1.LastStems!;
        Stems2 = _providers2.LastStems!;
    }

    public RecordingLogFactory Logs { get; } = new();
    public ManualFrameClock Clock { get; } = new(new DateTime(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc));
    public CoreStack Core { get; }
    public Deck Deck1 { get; }
    public Deck Deck2 { get; }
    public StemMixDataProvider Stems1 { get; }
    public StemMixDataProvider Stems2 { get; }
    public JogRecency Recency { get; }
    public ScratchEngine Scratch { get; }
    public IMagnetSnap Magnet { get; }
    public Platter Platter { get; }
    public IDeckSession Session2 => Core.Decks.Deck2;

    /// <summary>Both decks at <paramref name="speed"/> (the tempo fader) with Key lock as given, cued at
    /// <paramref name="seconds"/>, then PLAY pressed on both.</summary>
    public void StartBoth(double seconds, bool keyLock, double speed)
    {
        foreach (var deck in new[] { Deck1, Deck2 })
        {
            deck.KeyLock = keyLock;
            deck.TempoPosition = 0.5 + (speed - 1.0) / (2 * deck.TempoRange);
            deck.SeekRelative(seconds);
        }
        Render(BufferFrames / (double)Rate);   // the cue lands (seeks apply on the next callback)
        Core.Playback.OnPlayPressed(0);
        Core.Playback.OnPlayPressed(1);
    }

    /// <summary>Plays <paramref name="seconds"/> of audio, one callback buffer and one frame at a time.</summary>
    public void Render(double seconds)
    {
        int buffers = (int)Math.Ceiling(seconds * Rate / BufferFrames);
        for (int i = 0; i < buffers; i++)
        {
            // A paused SoundPlayer does not pull from its provider.
            if (Deck1.IsPlaying) Stems1.ReadBytes(_buffer);
            if (Deck2.IsPlaying) Stems2.ReadBytes(_buffer);
            Clock.Advance(TimeSpan.FromSeconds(BufferFrames / (double)Rate));
            Clock.Tick();
        }
    }

    /// <summary>Plays <paramref name="seconds"/> as the desk does: the audio callback pulls
    /// <paramref name="periodFrames"/> at a time (PipeWire's quantum, 960 = 20 ms) and the UI frame ticks every
    /// <paramref name="frameSec"/> (60 Hz) on its own clock, so a frame reads a play position that only moves a
    /// whole audio period at a time, as on the desk.</summary>
    public void RenderDesk(double seconds, int periodFrames = 960, double frameSec = 1.0 / 60, Action? onFrame = null)
    {
        var buffer = new float[periodFrames * 2];
        double periodSec = periodFrames / (double)Rate;
        double t = 0, nextCallback = 0, nextFrame = frameSec;
        while (t < seconds)
        {
            if (nextCallback <= nextFrame)
            {
                if (Deck1.IsPlaying) Stems1.ReadBytes(buffer);
                if (Deck2.IsPlaying) Stems2.ReadBytes(buffer);
                nextCallback += periodSec;
                continue;
            }
            Clock.Advance(TimeSpan.FromSeconds(nextFrame - t));
            t = nextFrame;
            nextFrame += frameSec;
            Clock.Tick();
            onFrame?.Invoke();
        }
    }

    /// <summary>The magnet's "snap:" lines so far.</summary>
    public int Snaps => Logs.Lines.Count(l => l.Message.Contains("snap:"));

    /// <summary>PLAY/PAUSE on deck 2 while it plays: the vinyl brake, rendered until it has parked.</summary>
    public void PauseDeck2()
    {
        Core.Playback.OnPlayPressed(1);
        Render(1.0);
    }

    public void PlayDeck2() => Core.Playback.OnPlayPressed(1);

    /// <summary>The side ring turned <paramref name="ticks"/> (the FLX4's pitch bend on a playing deck), spread
    /// over frames as a hand turns it.</summary>
    public void SideRing(int ticks) => Turn(ticks, PlatterSurface.SideRing, shifted: false, touch: false);

    /// <summary>Hand on the top platter, turned <paramref name="ticks"/>, lifted: a scrub of a playing deck.</summary>
    public void TopScrub(int ticks) => Turn(ticks, PlatterSurface.Top, shifted: false, touch: true);

    /// <summary>SHIFT + top platter turned <paramref name="ticks"/>: the silent search.</summary>
    public void ShiftSearch(int ticks) => Turn(ticks, PlatterSurface.Top, shifted: true, touch: false);

    private void Turn(int ticks, PlatterSurface surface, bool shifted, bool touch)
    {
        var origin = new Origin(InterfaceIds.Controller, "deck.jog", "jog.turn");
        if (touch) Platter.Handle(new TouchPlatter(1, true, false, origin));
        int step = Math.Sign(ticks);
        for (int i = 0; i < Math.Abs(ticks); i++)
        {
            Platter.Handle(new TurnPlatter(1, step, surface, shifted, origin));
            Render(BufferFrames / (double)Rate);
        }
        if (touch) Platter.Handle(new TouchPlatter(1, false, false, origin));
        Render(1.5);   // the hand is off: scratch hand-back, jog idle, any magnet snap
    }

    /// <summary>Deck 2's offset from deck 1, in frames, folded into one loop period: how far deck 2 is ahead
    /// within <paramref name="period"/> frames. Both decks play the same track at the same speed, so this holds
    /// still while nobody touches deck 2, whether or not it loops (a loop jumps by exactly one period).</summary>
    public long Offset(long period)
    {
        long d = (Deck2.PositionFrames - Deck1.PositionFrames) % period;
        if (d < 0) d += period;
        if (d >= period / 2) d -= period;
        return d;
    }

    public void Dispose() => _engine.Dispose();

    private void Load(IDeckSession session, Deck deck, AudioFormat format, int seed)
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
        session.LoadTrack(new Track($"loop-nudge-{seed}.wav", "Loop nudge", "Test", TimeSpan.FromSeconds(TrackSeconds)),
            $"loop-nudge-{seed}.wav", Stem());
        var stems = new StemSamples(Stem(), Stem(), Stem(), Stem());
        deck.Loading.SwitchToStemMode(deck.Loading.BuildStemProvider(stems), stems);
        double beat = 60.0 / Bpm;
        var beats = Enumerable.Range(0, (int)((TrackSeconds - FirstBeatSec) / beat)).Select(i => FirstBeatSec + i * beat).ToArray();
        deck.Analysis.Set(new BasicAnalysis(
            new WaveformPeaks(Min: [-0.5f], Max: [0.5f], Low: [0.1f], Mid: [0.2f], High: [0.3f], SamplesPerPeak: 1024, SampleRate: Rate),
            Bpm, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        session.SyncPlayPosition();
    }
}
