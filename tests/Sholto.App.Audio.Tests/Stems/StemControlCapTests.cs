using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tests.Stems;

/// <summary>Automation's stem cap multiplies the group's own gain.</summary>
public class StemControlCapTests
{
    private const int Frames = 256;

    // Only the drums make sound.
    private StemSamples Stems()
    {
        var drums = new float[Frames * 2];
        Array.Fill(drums, 1f);
        var silent = new float[Frames * 2];
        return new StemSamples(drums, silent, silent, silent);
    }

    private float Output(Action<StemControl> set)
    {
        using var live = new OfflineStems().Load(Stems());
        set(new StemControl(live.Playback));
        return Read(live);
    }

    private float Read(OfflineStems live) => live.Play(64)[10];

    [Fact]
    public void Stem_cap_multiplies_the_group_gain()
    {
        var open = Output(_ => { });
        Assert.True(open > 0.1f, $"open output {open}");

        Assert.Equal(open * 0.5f, Output(s => s.SetStemGroupCap(0, 0.5)), 3);
        Assert.Equal(open, Output(s => { s.SetStemGroupCap(0, 0); s.SetStemGroupCap(0, 1); }), 5);
        Assert.Equal(open, Output(s => s.SetStemGroupCap(1, 0)), 5);
    }

    [Fact]
    public void A_muted_group_stays_silent_whatever_the_cap() =>
        Assert.Equal(0f, Output(s => { s.SetStemGroup(0, false); s.SetStemGroupCap(0, 1); }), 5);

    [Fact]
    public void A_cap_set_before_the_stems_arrive_is_on_them_when_they_do()
    {
        using var live = new OfflineStems();
        var stems = new StemControl(live.Playback);
        stems.SetStemGroupCap(0, 0);

        live.Load(Stems(), stems.ApplyTo);

        Assert.Equal(0f, Read(live), 5);
    }
}
