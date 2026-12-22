using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Music;
using Sholto.App.Decks;
using Sholto.Data.Appearance;
using Sholto.Data.Timing;
using Xunit;

namespace Sholto.App.Tests.Decks;

/// <summary>The sections are labelled for the loaded track's music style: the style given at the last rebind reaches the layout.</summary>
public class DeckAnalysisEventsStyleTests
{
    private readonly BasicAnalysis _basic = new(
        new WaveformPeaks(Min: [-0.5f], Max: [0.5f], Low: [0.1f], Mid: [0.2f], High: [0.3f], SamplesPerPeak: 1024, SampleRate: 48000), 0, [], []);

    [Fact]
    public void Basic_analysis_landing_builds_the_layout_for_the_style_of_the_last_rebind()
    {
        var ports = new ScriptedPorts(new TestDeckFactory().Create());
        var layouts = new RecordingSectionLayoutFactory();
        var events = new DeckAnalysisEvents(ports.Loading, layouts, new ImmediateAppThread());

        events.Rebind(MusicStyle.Dance);
        ports.Loading.Analysis.Set(_basic);
        events.Rebind(MusicStyle.Unknown);
        ports.Loading.Analysis.Set(_basic);

        Assert.Equal([MusicStyle.Dance, MusicStyle.Unknown], layouts.Styles);
    }
}
