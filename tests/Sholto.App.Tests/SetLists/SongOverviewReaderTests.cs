using Sholto.App.Analysis.Analyzers;
using Sholto.Data.Appearance;
using Xunit;

namespace Sholto.App.Tests.SetLists;

public sealed class SongOverviewReaderTests
{
    private BasicAnalysis Analysis(float[] low, float[] mid, float[] high) =>
        new(new WaveformPeaks(low, low, low, mid, high, 1024, 48000), 120, [], []);

    private SongRig Rig()
    {
        var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis([0.1f, 0.9f, 0.2f, 0.3f, 0.8f], [0f, 0f, 0.5f, 0f, 0f], [0.4f, 0.3f, 0.2f, 0.1f, 0f]);
        return rig;
    }

    [Fact]
    public async Task Each_column_holds_the_largest_value_of_each_band()
    {
        using var rig = Rig();

        var overview = await rig.Overviews.ReadAsync(rig.Song().TrackId, 2);

        Assert.Equal([0.9f, 0.8f], overview!.Low);
        Assert.Equal([0f, 0.5f], overview.Mid);
        Assert.Equal([0.4f, 0.2f], overview.High);
    }

    [Theory]
    [InlineData(-3, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(4096, 4096)]
    [InlineData(5000, 4096)]
    public async Task The_columns_are_held_to_1_to_4096(int asked, int given)
    {
        using var rig = Rig();

        var overview = await rig.Overviews.ReadAsync(rig.Song().TrackId, asked);

        Assert.Equal((given, given, given), (overview!.Low.Length, overview.Mid.Length, overview.High.Length));
        Assert.Equal(0.9f, overview.Low.Max());
    }

    [Fact]
    public async Task No_song_no_analysis_no_database_and_a_failed_read_give_nothing()
    {
        using var rig = new SongRig();
        using var closed = new SongRig(databaseOpen: false);

        Assert.Null(await rig.Overviews.ReadAsync(Guid.NewGuid(), 10));
        Assert.Null(await rig.Overviews.ReadAsync(Guid.Empty, 10));
        Assert.Null(await rig.Overviews.ReadAsync(rig.Song().TrackId, 10));
        Assert.Null(await closed.Overviews.ReadAsync(closed.Song().TrackId, 10));

        rig.Analyses.Fails = new InvalidOperationException("disk on fire");
        Assert.Null(await rig.Overviews.ReadAsync(rig.Song().TrackId, 10));
        Assert.Contains(rig.Logs.Lines, line => line.Message.Contains("disk on fire"));
    }
}
