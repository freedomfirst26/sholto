using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Processing;
using Sholto.App.Audio.Decoding;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.App.Library.Markers;
using Sholto.App.Tests.Library;
using Sholto.App.Tests.Segments;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Tests.Decks;

/// <summary>Two deck sessions whose transport records its seeks (and moves the scripted playhead), a library
/// that has scanned the three rig tracks, and a <see cref="DeckHotCues"/> over a <see cref="FakeHotCueStore"/>.</summary>
internal sealed class HotCueRig
{
    public static readonly Track Alpha = new("/music/a.mp3", "Alpha", "Zed", TimeSpan.FromMinutes(3));
    public static readonly Track Bravo = new("/music/b.mp3", "Bravo", "Abe", TimeSpan.FromMinutes(4));

    private readonly ScriptedPorts[] _ports;
    private readonly LibrarySessionRig _library;

    public HotCueRig(HotCueOptions? options = null)
    {
        var ports1 = new ScriptedPorts(new TestDeckFactory().Create());
        var ports2 = new ScriptedPorts(new TestDeckFactory().Create());
        _ports = [ports1, ports2];
        Transports = [new SeekRecordingTransport(ports1), new SeekRecordingTransport(ports2)];
        Deck1 = new DeckSessionRig(new SeekRecordingPorts(ports1, Transports[0])).Session;
        Deck2 = new DeckSessionRig(new SeekRecordingPorts(ports2, Transports[1])).Session;
        _library = new LibrarySessionRig(Deck1, Deck2, Alpha, Bravo);
        _library.Scan();
        CuePoint = new DeckCuePoint(_library.Decks, Saves("CuePoint"), Bus, Clock, Options.Create(new CuePointOptions()));
        HotCues = new DeckHotCues(_library.Decks, Saves("HotCue"), Bus, Options.Create(options ?? new HotCueOptions()));
    }

    private readonly MarkerWriteQueue _writes = new();

    private DeckTrackSaves Saves(string logName) => new(_library.Decks, Library, new ImmediateAppThread(), _writes, Logs.Create(logName));

    public IDeckSession Deck1 { get; }
    public IDeckSession Deck2 { get; }
    public DataBus Bus => _library.Bus;
    /// <summary>Every line the hot cues and the library under them wrote.</summary>
    public RecordingLogFactory Logs => _library.Logs;
    public LibrarySession Library => _library.Library;
    public FakeHotCueStore Store { get; } = new();
    public DeckHotCues HotCues { get; }
    public ManualFrameClock Clock { get; } = new(new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc));
    public FakeCuePointStore CueStore { get; } = new();
    public DeckCuePoint CuePoint { get; }
    public SeekRecordingTransport[] Transports { get; }

    public Guid IdOf(Track track) => Library.TrackIdFor(track.FilePath);

    /// <summary>Loads <paramref name="track"/> on deck 1 with a 120 BPM grid (a beat every 0.5 s) and parks the playhead.</summary>
    public void Load(Track track, double playheadSec = 0)
    {
        Deck1.BeginLoad(track);
        Deck1.LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);
        _ports[0].Loading.Analysis.Set(new SyntheticTrackBuilder(120).AddStandardStructure().Build().Analysis);
        Park(playheadSec);
    }

    /// <summary>Loads <paramref name="track"/> on deck 2 too, as when both decks hold the same track.</summary>
    public void LoadDeck2(Track track)
    {
        Deck2.BeginLoad(track);
        Deck2.LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);
        _ports[1].Loading.Analysis.Set(new SyntheticTrackBuilder(120).AddStandardStructure().Build().Analysis);
    }

    public void Park(double sec) => _ports[0].ScriptedPlayhead.PositionFrames = (long)(sec * AudioFileDecoder.TargetSampleRate);

    public void SetPlaying(bool playing)
    {
        _ports[0].ScriptedLoading.IsPlaying = playing;
        Deck1.SyncPlayPosition();   // the session follows the transport once a frame
    }
}
