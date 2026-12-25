using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data.Appearance;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Performance;
using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.TestSupport.Decks;
using Sholto.TestSupport.Diagnostics;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests.Loading;

/// <summary>Deck 1 as the app has it, from PLAY to the player: a real <see cref="Deck"/> (attached to an engine with no device
/// started) under a real session, the real PLAY requests, scratch engine, frame tick and hot cues, on a manual clock. The test decides
/// when a load begins and when it lands.</summary>
internal sealed class DeckLoadRig : IDisposable
{
    private const double FrameSec = 1 / 60.0;
    private const double Seconds = 30;
    private const int Rate = AudioFileDecoder.TargetSampleRate;

    public static readonly Track Old = new("/music/made-up/old.flac", "Old", "A", TimeSpan.FromSeconds(Seconds));
    public static readonly Track New = new("/music/made-up/new.flac", "New", "B", TimeSpan.FromSeconds(Seconds));

    private readonly MiniAudioEngine _engine = new();
    private readonly ManualFrameClock _clock = new(new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc));

    private double _bpm = 120;

    public DeckLoadRig()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var appThread = new ImmediateAppThread();
        var logs = new RecordingLogFactory();
        var sections = new PhraseSectionAnalyzer(new BarFeatureExtractor(new PhraseSectionOptions()),
            new PhraseSectionLabeler(new PhraseSectionOptions()), new PhraseSectionOptions());
        var ports = new TestDeckFactory { Finds = _ => Analysis(_bpm) }.Create();
        Deck = (Deck)ports.Tempo;
        Deck.AttachEngine(_engine, new AudioFormat { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 });
        Session = new DeckSessionFactory(new FixedDeckFactory(ports), sections, _clock, appThread, bus, logs, new NullAudioCallbackStamp()).Create(0);
        var other = new DeckSessionFactory(new TestDeckFactory(), sections, _clock, appThread, bus, logs, new NullAudioCallbackStamp()).Create(1);
        var decks = new DeckPair(Session, other);
        HotCues = new DeckHotCues(decks, new OneTrackSaves(), bus, Options.Create(new HotCueOptions()));
        HotCues.Attach(CueStore);
        Playback = new PlaybackRequests(decks);
        var options = Options.Create(new ScratchOptions());
        var recency = new JogRecency(_clock, options);
        Scratch = new ScratchEngine(decks, Playback, recency, _clock, options, logs.Create("scratch"));
        new PerformanceTick(_clock, decks, new NoMagnet(), new JogSeek(decks, recency), Scratch).Start();
    }

    public Deck Deck { get; }
    public IDeckSession Session { get; }
    public PlaybackRequests Playback { get; }
    public ScratchEngine Scratch { get; }
    public DeckHotCues HotCues { get; }
    public OneCueStore CueStore { get; } = new();

    /// <summary>The old track is on the deck, stopped, analysed at <paramref name="bpm"/> BPM and, unless the test says otherwise, with its stems.</summary>
    public void PutOldTrackOn(double bpm = 120, double bpmMultiplier = 1.0, bool stems = true)
    {
        _bpm = bpm;
        Session.BeginLoad(Old, bpmMultiplier);
        Session.LoadTrack(Old, Old.FilePath, Silence(), bpmMultiplier);
        // The deck's own analysis run finds it, on the pool, as in the app.
        Assert.True(SpinWait.SpinUntil(() => Deck.Analysis.Basic is not null, TimeSpan.FromSeconds(30)), "the old track was never analysed");
        if (stems)
        {
            var samples = new StemSamples(Silence(), Silence(), Silence(), Silence());
            Deck.Loading.SwitchToStemMode(Deck.Loading.BuildStemProvider(samples), samples);
        }
        Frames(1);
    }

    private BasicAnalysis Analysis(double bpm)
    {
        var beats = Enumerable.Range(0, (int)(Seconds * bpm / 60)).Select(i => i * 60 / bpm).ToArray();
        return new BasicAnalysis(
            new WaveformPeaks(Min: [-0.5f], Max: [0.5f], Low: [0.1f], Mid: [0.2f], High: [0.3f], SamplesPerPeak: 1024, SampleRate: Rate),
            bpm, beats, beats.Where((_, i) => i % 4 == 0).ToArray());
    }

    public void BeginNewTrack() => Session.BeginLoad(New);

    public void LandNewTrack() => Session.LoadTrack(New, New.FilePath, Silence());

    public void PressPlay() => Playback.OnPlayPressed(0);

    /// <summary>Starts the deck and lets a frame see it.</summary>
    public void PlayOldTrack()
    {
        PressPlay();
        Frames(2);
        Assert.True(Deck.IsPlaying);
    }

    /// <summary>Lets <paramref name="count"/> frames of the app pass.</summary>
    public void Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            _clock.Advance(TimeSpan.FromSeconds(FrameSec));
            _clock.Tick();
        }
    }

    public void Dispose() => _engine.Dispose();

    private float[] Silence() => new float[(int)(Seconds * Rate) * 2];
}
