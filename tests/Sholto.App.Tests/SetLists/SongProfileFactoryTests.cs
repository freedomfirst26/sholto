using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.SetLists;
using Sholto.App.Tests.Segments;
using Sholto.Data.Appearance;
using Sholto.Data.Cues;
using Sholto.Data.Library;
using Sholto.Data.SetLists;
using Sholto.Data.VocalClash;
using Xunit;

namespace Sholto.App.Tests.SetLists;

/// <summary>A song at 120 BPM (2 s a bar) with its first downbeat at 1 s and 10 whole bars.</summary>
public sealed class SongProfileFactoryTests
{
    private const int Columns = 220;   // 0.1 s each: 22 s

    private readonly TrackSummary _song = new("/music/a.wav", "A", "Artist", TimeSpan.FromSeconds(99)) { TrackId = Guid.NewGuid() };

    private BasicAnalysis Analysis()
    {
        var band = new float[Columns];
        var (beats, downbeats) = new Beatgrid(1, 0.5, 4, Columns * 0.1).Materialise();
        return new BasicAnalysis(new WaveformPeaks(band, band, band, band, band, 4800, 48000), 120, beats, downbeats);
    }

    private SongProfile Create(float[] loudness, IReadOnlyList<VocalRegion>? detected, params SongSection[] sections)
    {
        var none = new float[loudness.Length];
        var features = new BarFeatures(loudness, loudness, loudness, none, none, none);
        return new SongProfileFactory(new FixedSectionLayouts(sections), new FixedBarFeatureExtractor(features), new VocalRegionsFactory())
            .Create(_song, Analysis(), detected, []);
    }

    private IReadOnlyList<BarSpan>? Vocals(params VocalRegion[] detected) => Create([], detected).VocalBars;

    [Fact]
    public void Energy_is_one_to_ten_against_the_loudest_section()
    {
        var profile = Create([0.3f, 0.3f, 0.6f, 0.6f, 0.001f, 0.001f], null,
            new SongSection(SectionKind.Intro, 0, 2), new SongSection(SectionKind.Drop, 2, 2), new SongSection(SectionKind.Outro, 4, 2));

        Assert.Equal(
            [new SongProfileSection(DeckKind("Intro"), 0, 2, 5), new SongProfileSection(DeckKind("Drop"), 2, 2, 10), new SongProfileSection(DeckKind("Outro"), 4, 2, 1)],
            profile.Sections);
    }

    private Sholto.Data.Decks.DeckSectionKind DeckKind(string name) => Enum.Parse<Sholto.Data.Decks.DeckSectionKind>(name);

    [Fact]
    public void Silence_and_a_section_past_the_measured_bars_have_the_least_energy()
    {
        var silent = Create([0f, 0f], null, new SongSection(SectionKind.Intro, 0, 2));
        var past = Create([0.5f, 0.5f], null, new SongSection(SectionKind.Drop, 0, 2), new SongSection(SectionKind.Outro, 2, 1));

        Assert.Equal(1, Assert.Single(silent.Sections).Energy);
        Assert.Equal([10, 1], past.Sections.Select(section => section.Energy));
    }

    [Fact]
    public void The_grid_and_phrase_lines_are_the_layouts()
    {
        var profile = Create([], null);

        Assert.Equal(SongProfileState.Ready, profile.State);
        Assert.Equal((1.0, 2.0, 11), (profile.FirstDownbeatSec, profile.BarPeriodSec, profile.TotalBars));
        Assert.Equal(new DeckPhraseGrid(4, 8), profile.PhraseGrid);
        Assert.Equal(22, profile.DurationSec, 9);   // the audio's length, not the tag's
    }

    [Fact]
    public void The_tempo_is_the_grids_with_the_half_or_double_choice_beside_it()
    {
        var none = new BarFeatures([], [], [], [], [], []);
        var profile = new SongProfileFactory(new FixedSectionLayouts([]), new FixedBarFeatureExtractor(none), new VocalRegionsFactory())
            .Create(_song with { BpmMultiplier = 0.5 }, Analysis(), null, []);

        Assert.Equal((120.0, 0.5), (profile.Bpm, profile.BpmMultiplier));
    }

    [Fact]
    public void Vocals_not_scanned_and_no_vocals_differ()
    {
        Assert.Null(Create([], null).VocalBars);
        Assert.Empty(Vocals()!);
    }

    [Fact]
    public void A_vocal_counts_every_bar_it_touches()
    {
        Assert.Equal([new BarSpan(1, 2)], Vocals(new VocalRegion(3.5, 5.5))!);
        Assert.Equal([new BarSpan(1, 1)], Vocals(new VocalRegion(3, 5))!);   // exactly bar 1
    }

    [Fact]
    public void Vocals_whose_bars_touch_or_overlap_are_one_span()
    {
        Assert.Equal([new BarSpan(0, 3), new BarSpan(4, 1)],
            Vocals(new VocalRegion(9.5, 10), new VocalRegion(1.5, 2), new VocalRegion(1.6, 4), new VocalRegion(5.5, 6), new VocalRegion(1.7, 1.8))!);
    }

    [Fact]
    public void Vocals_outside_the_bars_are_left_out()
    {
        Assert.Equal([new BarSpan(0, 1), new BarSpan(10, 1)],
            Vocals(new VocalRegion(0.1, 0.9), new VocalRegion(0.5, 2), new VocalRegion(21.5, 40), new VocalRegion(30, 31))!);
    }
}
