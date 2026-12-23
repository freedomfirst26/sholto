using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Interface.Bench.Phrases;

namespace Sholto.Interface.Bench.Tests.Phrases;

public sealed class PhraseTrackResultFactoryTests
{
    // 120 BPM, 4 beats a bar: a bar is 2 s, bar n starts at 2n s.
    private readonly Beatgrid _grid = new(0.0, 0.5, 4, 400.0);
    private readonly PhraseTrackResultFactory _factory = new(new PhraseBoundaryMatcher(), Options.Create(new PhraseMetricsOptions()));

    private SongSection Section(int start, int bars) => new(SectionKind.Section, start, bars);

    private PhraseSectionAnalysis Analysis(SongSection[] sections, params PhraseChangePoint[] changes) => new(new PhraseGrid(0), sections, changes);

    [Fact]
    public void LabelsAreRoundedToTheNearestDownbeatAndSetAgainstTheNearestBoundary()
    {
        var sections = new[] { Section(0, 16), Section(16, 16), Section(32, 16) };
        var analysis = Analysis(sections, new PhraseChangePoint(15, 2.0f, 16), new PhraseChangePoint(32, 0.7f, 32));

        var result = _factory.Create("t", _grid, [30.0, 64.4], analysis);

        Assert.Equal(new PhraseLabelRow(30.0, 15, 16, 1, 1, 2.0f), result.Rows[0]);
        Assert.Equal(new PhraseLabelRow(64.4, 32, 32, 0, 0, 0.7f), result.Rows[1]);
        Assert.Equal(new[] { 16, 32 }, result.Boundaries.Select(b => b.Bar).ToArray());
    }

    [Fact]
    public void ABoundaryThatIsLateByFourBarsReadsPlusFour()
    {
        var sections = new[] { Section(0, 32), Section(32, 32) };

        var result = _factory.Create("t", _grid, [56.0], Analysis(sections, new PhraseChangePoint(28, 1f, 32)));

        Assert.Equal(28, result.Rows[0].LabelBar);
        Assert.Equal(4, result.Rows[0].BarError);
        Assert.Equal(4, result.Rows[0].SnapDistance);
    }

    [Fact]
    public void WhenSeveralChangesSnapToOneLineTheStrongestIsTheBoundarysChange()
    {
        var sections = new[] { Section(0, 16), Section(16, 16) };
        var analysis = Analysis(sections, new PhraseChangePoint(14, 0.5f, 16), new PhraseChangePoint(17, 1.5f, 16));

        var boundary = _factory.Create("t", _grid, [32.0], analysis).Boundaries.Single();

        Assert.Equal(new PhraseBoundary(16, 32.0, 17, -1, 1.5f), boundary);
    }

    [Fact]
    public void ADetectionWithNoLabelWithinThreeSecondsIsUnmatched()
    {
        var sections = new[] { Section(0, 16), Section(16, 16), Section(32, 16) };

        var result = _factory.Create("t", _grid, [32.0], Analysis(sections, new PhraseChangePoint(16, 1f, 16)));

        var unmatched = Assert.Single(result.Unmatched);
        Assert.Equal(32, unmatched.Bar);
        Assert.Null(unmatched.SnapDistance);
    }

    [Fact]
    public void ATrackWithOneSectionHasNoBoundariesAndEveryLabelIsUndetected()
    {
        var result = _factory.Create("t", _grid, [32.0], Analysis([Section(0, 64)]));

        Assert.Empty(result.Boundaries);
        Assert.Equal(new PhraseLabelRow(32.0, 16, null, null, null, null), result.Rows.Single());
    }
}
