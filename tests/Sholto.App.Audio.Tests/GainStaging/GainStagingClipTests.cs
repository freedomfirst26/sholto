using Xunit;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;

namespace Sholto.App.Audio.Tests.GainStaging;

/// <summary>Two hot decks (full-scale tones, Trim +12 dB, every EQ band +6 dB, both cued, MASTER CUE on, phones mixing both
/// sides) through the live path: neither bus ever goes over -0.3 dBFS, though the same mix without the limiter would be
/// far over full scale.</summary>
public sealed class GainStagingClipTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;
    private readonly float _limit = (float)Math.Pow(10, -0.3 / 20);

    private float[] RenderHot(LivePathRig rig, int channels, int frames)
    {
        foreach (double hz in new[] { 1000.0, 1250.0 })
        {
            var deck = rig.Deck(hz, 0.0);
            deck.SetParam(TrimEffect.EffectKey, TrimEffect.PositionParamId, 1.0); // +12 dB
            for (int band = 0; band < 3; band++) deck.SetEq(band, 1.0);         // +6 dB
            deck.CueActive = true;
        }
        var (master, _) = rig.Device(channels, masterCue: true, mix: new HeadphoneMixGains(1f, 1f));
        return rig.Live(master, channels, frames);
    }

    private double PeakDbfs(float[] buffer, int channels, int channel)
    {
        float peak = 0;
        for (int i = channel; i < buffer.Length; i += channels) peak = MathF.Max(peak, MathF.Abs(buffer[i]));
        return 20 * Math.Log10(peak);
    }

    [Fact]
    public void Two_hot_decks_never_exceed_minus_0_3_dBFS_on_either_bus()
    {
        using var rig = new LivePathRig();
        var buffer = RenderHot(rig, 4, LivePathRig.Rate * 2);

        using var unlimited = new LivePathRig(new GainStagingOptions { LimiterCeilingDb = 60, LimiterLookaheadMs = 0 });
        var raw = RenderHot(unlimited, 4, LivePathRig.Rate * 2);

        for (int ch = 0; ch < 4; ch++)
            _output.WriteLine($"ch{ch + 1}: peak {PeakDbfs(buffer, 4, ch):0.00} dBFS limited, {PeakDbfs(raw, 4, ch):0.00} dBFS without the limiter");
        Assert.All(buffer, s => Assert.True(MathF.Abs(s) <= _limit, $"{s} over -0.3 dBFS"));
        Assert.True(PeakDbfs(raw, 4, 0) > 6, "the scenario must be hot enough to need the limiter");
        // Limited, not muted: the master still sits right under the ceiling.
        Assert.True(PeakDbfs(buffer, 4, 0) > -1.5);
    }

    [Fact]
    public void A_stereo_device_is_limited_too()
    {
        using var rig = new LivePathRig();
        var buffer = RenderHot(rig, 2, LivePathRig.Rate);
        Assert.All(buffer, s => Assert.True(MathF.Abs(s) <= _limit, $"{s} over -0.3 dBFS"));
    }
}
