using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Stems;
using Xunit;

namespace Sholto.App.Audio.Tests.Decks;

/// <summary>One press announces one loop, already at its final length: no in-between loop reaches a listener.</summary>
public class BeatLoopPublishTests
{
    private const int Rate = 48000;
    private const int TrackSeconds = 40;
    private const long SamplesPerBeat = Rate;   // 120 BPM, interleaved stereo

    private readonly List<LoopRegion?> _changes = [];
    private readonly DeckLooping _looping;

    public BeatLoopPublishTests()
    {
        var stems = new StemMixDataProvider(new StemSamples([], [], [], []), Rate, Options.Create(new LoopOptions()));
        var analysis = new TrackAnalysis();
        var beats = Enumerable.Range(0, TrackSeconds * 2).Select(i => i * 0.5).ToArray();
        analysis.Set(new BasicAnalysis(null!, 120, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        _looping = new DeckLooping(() => stems, () => analysis, () => 0, () => TrackSeconds * Rate,
            Options.Create(new LoopOptions()), new RecordingLogFactory().Create("Deck"));
        _looping.LoopChanged += _changes.Add;
    }

    [Theory]
    [InlineData(0.25)]
    [InlineData(1)]
    [InlineData(8)]
    public void Engaging_a_loop_announces_it_once(double beats)
    {
        _looping.EnableBeatLoopBeats(beats);

        Assert.Equal([new LoopRegion(0, (long)(beats * SamplesPerBeat))], _changes);
    }

    [Theory]
    [InlineData(4, 0.25)]
    [InlineData(1, 32)]
    public void Resizing_a_loop_announces_it_once(double from, double to)
    {
        _looping.ResizeOrToggleBeatLoopBeats(from);
        _changes.Clear();

        _looping.ResizeOrToggleBeatLoopBeats(to);

        Assert.Equal([new LoopRegion(0, (long)(to * SamplesPerBeat))], _changes);
    }

    [Fact]
    public void A_loop_too_short_to_halve_announces_nothing()
    {
        _looping.EngageLoop(10, 10 + 40.0 / Rate, 4);
        _changes.Clear();

        _looping.ResizeOrToggleBeatLoopBeats(1);

        Assert.Empty(_changes);
    }
}
