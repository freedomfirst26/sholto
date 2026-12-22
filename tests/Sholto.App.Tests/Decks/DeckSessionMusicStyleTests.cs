using Sholto.App.Analysis.Music;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Tests.Segments;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Xunit;

namespace Sholto.App.Tests.Decks;

/// <summary>Every way of loading a track resolves its genre tag to a <see cref="MusicStyle"/>, which its sections are labelled in.</summary>
public class DeckSessionMusicStyleTests
{
    private readonly RecordingPhraseSectionAnalyzer _analyzer = new();
    private readonly ScriptedPorts _ports = new(new TestDeckFactory().Create());
    private readonly IDeckSession _session;

    public DeckSessionMusicStyleTests()
    {
        _session = new DeckSessionFactory(new FixedDeckFactory(_ports), _analyzer, new MusicStyleFactory(new MusicStyleOptions()),
            new SettableFrameClock(), new ImmediateAppThread(), new DataBus(new ThrowingFailureSink()), new RecordingLogFactory(), new NullAudioCallbackStamp()).Create(0);
    }

    private Track WithGenre(string genre) => new("/tmp/a.mp3", "T", "A", TimeSpan.FromMinutes(3), genre);

    private void AnalysisLands() => _ports.Loading.Analysis.Set(new SyntheticTrackBuilder(128).AddStandardStructure().Build().Analysis);

    [Fact]
    public void BeginLoad_labels_in_the_style_of_the_tracks_genre()
    {
        _session.BeginLoad(WithGenre("Drum & Bass"));
        AnalysisLands();

        Assert.Equal([MusicStyle.Dance], _analyzer.Styles);
    }

    [Fact]
    public void LoadStreaming_labels_in_the_style_of_the_tracks_genre()
    {
        _session.LoadStreaming(WithGenre("Pop"), "/tmp/a.mp3");
        AnalysisLands();

        Assert.Equal([MusicStyle.Song], _analyzer.Styles);
    }

    [Fact]
    public void LoadTrack_replaces_the_style_of_the_track_before()
    {
        _session.BeginLoad(WithGenre("Drum & Bass"));
        _session.LoadTrack(WithGenre(""), "/tmp/a.mp3", new float[4]);
        AnalysisLands();

        Assert.Equal([MusicStyle.Unknown], _analyzer.Styles);
    }
}
