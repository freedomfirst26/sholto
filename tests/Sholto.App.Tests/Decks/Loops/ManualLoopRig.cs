using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Decks;
using Sholto.App.Decks.Loops;
using Sholto.App.Library;
using Sholto.App.Tests.Segments;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests.Decks.Loops;

/// <summary>Two real deck sessions whose transport records its seeks (and moves the scripted playhead) and whose
/// loop engine is scripted, with a <see cref="ManualLoopControl"/> over them. Deck 1 loads with a 120 BPM grid
/// (a beat every 0.5 s).</summary>
internal sealed class ManualLoopRig
{
    public static readonly Track Alpha = new("/music/a.mp3", "Alpha", "Zed", TimeSpan.FromMinutes(3));
    public static readonly Track Bravo = new("/music/b.mp3", "Bravo", "Abe", TimeSpan.FromMinutes(4));

    private readonly ScriptedPorts _ports1;

    public ManualLoopRig(ManualLoopOptions? options = null, IDeckLooping? looping = null)
    {
        _ports1 = new ScriptedPorts(new TestDeckFactory().Create());
        var ports2 = new ScriptedPorts(new TestDeckFactory().Create());
        Looping = looping ?? new RecordingLooping();
        Transport = new SeekRecordingTransport(_ports1);
        Deck1 = new DeckSessionRig(new LoopSeekPorts(_ports1, Transport, Looping)).Session;
        Deck2 = new DeckSessionRig(new LoopSeekPorts(ports2, new SeekRecordingTransport(ports2), new RecordingLooping())).Session;
        Bus.Subscribe(Edits);
        Control = new ManualLoopControl(new DeckPair(Deck1, Deck2), new BeatSnap(), new Sholto.App.Decks.MemoryCues.SavedLoopBeats(), Bus,
            Options.Create(options ?? new ManualLoopOptions()), Logs.Create("ManualLoop"));
    }

    public IDeckSession Deck1 { get; }
    public IDeckSession Deck2 { get; }
    public IDeckLooping Looping { get; }
    public RecordingLooping Recording => (RecordingLooping)Looping;
    public SeekRecordingTransport Transport { get; }
    public DataBus Bus { get; } = new(new ThrowingFailureSink());
    public RecordingLogFactory Logs { get; } = new();
    public RecordingHandler<DeckLoopEditChanged> Edits { get; } = new();
    public ManualLoopControl Control { get; }

    /// <summary>The last loop-edit state published for deck 1.</summary>
    public DeckLoopEditChanged LastEdit => Edits.Received.Last(e => e.Deck == 0);

    /// <summary>Loads <paramref name="track"/> on deck 1 with a 120 BPM grid and parks the playhead.</summary>
    public void Load(Track track, double playheadSec = 0)
    {
        Deck1.BeginLoad(track);
        Deck1.LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);
        _ports1.Loading.Analysis.Set(new SyntheticTrackBuilder(120).AddStandardStructure().Build().Analysis);
        Park(playheadSec);
    }

    /// <summary>Loads <paramref name="track"/> on deck 1 with no analysis, so no beatgrid.</summary>
    public void LoadWithoutGrid(Track track, double playheadSec = 0)
    {
        Deck1.BeginLoad(track);
        Deck1.LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);
        Park(playheadSec);
    }

    public void Park(double sec) => _ports1.ScriptedPlayhead.PositionFrames = (long)Math.Round(sec * AudioFileDecoder.TargetSampleRate);

    public void SetPlaying(bool playing) => _ports1.ScriptedLoading.IsPlaying = playing;

    /// <summary>Runs before each read of deck 1's play position: a test plays the audio thread there.</summary>
    public Action? OnPlayheadRead { set => _ports1.ScriptedPlayhead.OnRead = value; }

    /// <summary>Scripts a running loop on deck 1 from <paramref name="startSec"/> to <paramref name="endSec"/>.</summary>
    public void RunLoop(double startSec, double endSec)
    {
        Recording.EngageLoop(startSec, endSec, null);
        Recording.Engages.Clear();
        Recording.Calls.Clear();
    }
}
