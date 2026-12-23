using Sholto.App.Audio.Decoding;
using Sholto.App.Decks;
using Sholto.App.Mixer;
using Sholto.App.Tests.Library;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Decks;

/// <summary><see cref="SeekDeck"/> through a real deck session: the playhead goes to the asked time, and a seek that
/// makes no sense does nothing.</summary>
public class SeekDeckTests
{
    private static readonly Origin From = new(InterfaceIds.Bench, "test", "seek");

    private readonly SeekRecordingTransport _transport;
    private readonly ScriptedPorts _ports;
    private readonly DeckSessionRig _rig;
    private readonly TransportCommandHandlers _handlers;

    public SeekDeckTests()
    {
        _ports = new ScriptedPorts(new TestDeckFactory().Create());
        _transport = new SeekRecordingTransport(_ports);
        _rig = new DeckSessionRig(new SeekRecordingPorts(_ports, _transport));
        var other = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()));
        var pair = new DeckPair(_rig.Session, other.Session);
        var cuePoint = new NullDeckCuePoint();
        _handlers = new TransportCommandHandlers(pair, new PlaybackRequests(pair, new RecordingDeckHotCues(), cuePoint),
            new CueRouting(pair, new RecordingMasterCueOutput(), _rig.Bus), cuePoint);
    }

    private void LoadAt(double seconds)
    {
        var track = LibrarySessionRig.Alpha;
        _rig.Session.LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);
        _ports.ScriptedPlayhead.PositionFrames = (long)(seconds * AudioFileDecoder.TargetSampleRate);
    }

    [Fact]
    public void A_seek_moves_the_playhead_by_the_difference()
    {
        LoadAt(10);

        _handlers.Handle(new SeekDeck(0, 42.5, From));

        Assert.Equal(32.5, Assert.Single(_transport.Seeks), 6);
    }

    [Fact]
    public void A_negative_time_seeks_to_the_start()
    {
        LoadAt(10);

        _handlers.Handle(new SeekDeck(0, -5, From));

        Assert.Equal(-10, Assert.Single(_transport.Seeks), 6);
    }

    [Fact]
    public void An_empty_deck_is_left_alone()
    {
        _handlers.Handle(new SeekDeck(0, 42.5, From));

        Assert.Empty(_transport.Seeks);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_time_that_is_not_a_number_is_ignored(double seconds)
    {
        LoadAt(10);

        _handlers.Handle(new SeekDeck(0, seconds, From));

        Assert.Empty(_transport.Seeks);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void A_deck_that_does_not_exist_is_ignored(int deck)
    {
        LoadAt(10);

        _handlers.Handle(new SeekDeck(deck, 42.5, From));

        Assert.Empty(_transport.Seeks);
    }
}
