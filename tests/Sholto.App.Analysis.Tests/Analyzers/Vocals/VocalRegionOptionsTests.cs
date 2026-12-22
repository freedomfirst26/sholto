using Sholto.App.Analysis.Analyzers.Vocals;

namespace Sholto.App.Analysis.Tests.Analyzers.Vocals;

public class VocalRegionOptionsTests
{
    [Fact]
    public void Defaults_are_the_planned_values()
    {
        var o = new VocalRegionOptions();

        Assert.Equal(0.12f, o.PresenceThreshold);
        Assert.Equal(0.20, o.MinSpanSec);
        Assert.Equal(0.25, o.MergeGapSec);
        Assert.Equal(-18.0, o.MinVocalToMixDb);
        Assert.Equal(0.25, o.MinVoicedFraction);
        Assert.Equal(0.6, o.VoicedCorrelation);
        Assert.Equal(70.0, o.PitchMinHz);
        Assert.Equal(900.0, o.PitchMaxHz);
        Assert.Equal(16000, o.MeterRateHz);
        Assert.Equal(1024, o.MeterFrameSamples);
        Assert.Equal(512, o.PitchHopSamples);
    }
}
