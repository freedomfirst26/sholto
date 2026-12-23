using Microsoft.Extensions.Options;
using Sholto.App.Library.Rekordbox;
using Sholto.App.Browsing.Rekordbox;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>Only a steady 4/4 rekordbox grid comes across, anchored on a downbeat.</summary>
public class ImportedGridFactoryTests
{
    private readonly ImportedGridFactory _factory = new(Options.Create(new RekordboxImportOptions()));

    [Theory]
    [InlineData(1, 0.5)]
    [InlineData(2, 2.0)]
    [InlineData(3, 1.5)]
    [InlineData(4, 1.0)]
    public void The_downbeat_follows_the_first_beat_number(int battito, double downbeat)
    {
        var grid = _factory.Create([new RekordboxTempo(0.5, 120, "4/4", battito)]);

        Assert.NotNull(grid);
        Assert.Equal(120, grid.Bpm);
        Assert.Equal(downbeat, grid.DownbeatSec, 9);
    }

    [Fact]
    public void A_beat_number_outside_one_to_four_is_clamped() =>
        Assert.Equal(1.0, _factory.Create([new RekordboxTempo(0.5, 120, "4/4", 9)])!.DownbeatSec, 9);

    [Fact]
    public void No_tempos_give_no_grid() => Assert.Null(_factory.Create([]));

    [Fact]
    public void A_three_four_meter_gives_no_grid() => Assert.Null(_factory.Create([new RekordboxTempo(0, 120, "3/4", 1)]));

    [Fact]
    public void A_varying_tempo_gives_no_grid() =>
        Assert.Null(_factory.Create([new RekordboxTempo(0, 128.00, "4/4", 1), new RekordboxTempo(60, 128.30, "4/4", 1)]));

    [Fact]
    public void Tempo_points_within_the_tolerance_count_as_steady() =>
        Assert.Equal(128.00, _factory.Create([new RekordboxTempo(0, 128.00, "4/4", 1), new RekordboxTempo(60, 128.03, "4/4", 1)])!.Bpm);

    [Fact]
    public void A_single_tempo_keeps_its_exact_bpm() =>
        Assert.Equal(127.99, _factory.Create([new RekordboxTempo(0.1, 127.99, "4/4", 1)])!.Bpm);

    [Theory]
    [InlineData(19.9)]
    [InlineData(400.1)]
    [InlineData(0)]
    public void A_tempo_outside_20_to_400_gives_no_grid(double bpm) =>
        Assert.Null(_factory.Create([new RekordboxTempo(0, bpm, "4/4", 1)]));
}
