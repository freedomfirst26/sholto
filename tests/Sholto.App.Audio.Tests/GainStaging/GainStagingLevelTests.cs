using Xunit;
using Xunit.Abstractions;

namespace Sholto.App.Audio.Tests.GainStaging;

/// <summary>Levels through the live path: a 1 kHz sine at a known dBFS on a real deck (Trim centre, EQ flat, fader up) reaches
/// master and phones at exactly that level plus the one headroom gain (-6 dB), and Bench renders the same samples.</summary>
public sealed class GainStagingLevelTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;
    private const double Tone = 1000;
    private const int Window = 4800; // 100 cycles of 1 kHz: one exact DFT bin

    [Theory]
    [InlineData(-20.0)]
    [InlineData(-6.0)]
    [InlineData(0.0)]
    public void A_deck_at_trim_centre_reaches_master_at_its_level_plus_the_headroom(double sourceDbfs)
    {
        using var rig = new LivePathRig();
        rig.Deck(Tone, sourceDbfs);
        var (master, _) = rig.Device(4);
        var buffer = rig.Live(master, 4, 9600);

        double masterDb = rig.Dbfs(buffer, 4, 0, Tone, Window);
        _output.WriteLine($"1 kHz at {sourceDbfs:0.0} dBFS -> master {masterDb:0.000} dBFS (live, 4ch)");
        Assert.Equal(sourceDbfs - 6.0, masterDb, 2);
        Assert.Equal(masterDb, rig.Dbfs(buffer, 4, 1, Tone, Window), 6);
    }

    [Fact]
    public void A_cued_deck_reaches_the_phones_at_the_same_level_as_the_master()
    {
        using var rig = new LivePathRig();
        rig.Deck(Tone, -20.0).CueActive = true;
        var (master, _) = rig.Device(4);
        var buffer = rig.Live(master, 4, 9600);

        double phones = rig.Dbfs(buffer, 4, 2, Tone, Window);
        _output.WriteLine($"1 kHz at -20.0 dBFS, cued -> phones {phones:0.000} dBFS");
        Assert.Equal(-26.0, phones, 2);
        Assert.Equal(rig.Dbfs(buffer, 4, 0, Tone, Window), phones, 6);
    }

    [Fact]
    public void A_stereo_device_plays_the_same_level()
    {
        using var rig = new LivePathRig();
        rig.Deck(Tone, -20.0);
        var (master, _) = rig.Device(2);
        var buffer = rig.Live(master, 2, 9600);
        Assert.Equal(-26.0, rig.Dbfs(buffer, 2, 0, Tone, Window), 2);
    }

    [Fact]
    public void Bench_renders_the_same_samples_as_the_live_device()
    {
        using var live = new LivePathRig();
        live.Deck(Tone, -3.0);
        var (master, _) = live.Device(2);
        var liveOut = live.Live(master, 2, 9600);

        using var bench = new LivePathRig();
        bench.Deck(Tone, -3.0);
        var (_, router) = bench.Device(2);
        var benchOut = bench.Bench(router, 2, 9600);

        Assert.Equal(liveOut, benchOut);
    }
}
