using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Stores;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Tests.Analyzers.Vocals;

public class VocalRegionsFactoryTests
{
    private readonly VocalRegionsFactory _factory = new();
    private static readonly VocalRegion[] Detected = [new(1, 3), new(5, 8)];

    [Fact]
    public void No_edits_leave_the_detected_bars()
    {
        Assert.Equal(Detected, _factory.Create(Detected, []));
    }

    [Fact]
    public void An_erase_over_a_whole_bar_removes_it()
    {
        var result = _factory.Create(Detected, [new(4.9, 8.1, VocalRegionEditKind.Erase)]);

        Assert.Equal([new VocalRegion(1, 3)], result);
    }

    [Fact]
    public void An_erase_inside_a_bar_splits_it()
    {
        var result = _factory.Create(Detected, [new(6, 7, VocalRegionEditKind.Erase)]);

        Assert.Equal([new VocalRegion(1, 3), new VocalRegion(5, 6), new VocalRegion(7, 8)], result);
    }

    [Fact]
    public void An_add_joins_the_bars_it_touches_and_keeps_order()
    {
        var result = _factory.Create(Detected, [new(2.5, 5.5, VocalRegionEditKind.Add), new(10, 11, VocalRegionEditKind.Add)]);

        Assert.Equal([new VocalRegion(1, 8), new VocalRegion(10, 11)], result);
    }
}
