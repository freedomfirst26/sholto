using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.App.Tests.Segments;

/// <summary>Pins every <see cref="PhraseSectionOptions"/> default, so a tuning change is a deliberate edit here too.</summary>
public sealed class PhraseSectionOptionsDefaultsTests
{
    [Fact]
    public void Defaults_ArePinned()
    {
        var o = new PhraseSectionOptions();
        Assert.Equal(8, o.PhraseBars);
        Assert.Equal(4, o.SustainBars);
        Assert.Equal(0.03f, o.SilenceLevel);
        Assert.Equal(0.15f, o.KickFloor);
        Assert.Equal(0.10f, o.KickDepth);
        Assert.Equal(0.2f, o.KickHeadFraction);
        Assert.Equal(0.5f, o.BassFloor);
        Assert.Equal(0.2f, o.BassRamp);
        Assert.Equal(8, o.NoveltyBars);
        Assert.Equal(new[] { 1f, 1f, 1f, 1f, 1f, 0.5f }, o.NoveltyWeights);
        Assert.Equal(0.30f, o.ChangeMinStrength);
        Assert.Equal(4, o.ChangePeakGapBars);
        Assert.Equal(2, o.Snap8Bars);
        Assert.Equal(1, o.HalfPhraseSnapBars);
        Assert.Equal(2.0f, o.HalfPhraseMinStrength);
        Assert.Equal(4, o.MinSectionBars);
        Assert.Equal(0.4f, o.KeepStepLevel);
        Assert.Equal(0.85f, o.DropLowLevel);
        Assert.Equal(0.75f, o.DropHighLevel);
        Assert.Equal(0.6f, o.DanceDropHighLevel);
        Assert.Equal(0.1f, o.BuildExtendHighMargin);
        Assert.Equal(0.4f, o.DropKickMin);
        Assert.Equal(0.6f, o.DropBassMin);
        Assert.True(o.RisingExcludesDrop);
        Assert.Equal(0.5f, o.ReleaseMax);
        Assert.Equal(0.15f, o.RisingHigh);
        Assert.Equal(0.5f, o.BuildKickMin);
        Assert.Equal(2, o.FillMaxBars);
        Assert.Equal(0.33f, o.SustainedRiseShare);
        Assert.Equal(0.7f, o.MaxDropShare);
        Assert.Equal(0.8f, o.IntroOutroLevel);
        Assert.Equal(0.2f, o.RepeatDistance);
        Assert.Equal(new[]
        {
            "drum", "dnb", "jungle", "neurofunk", "liquid", "house", "techno", "trance", "dubstep", "garage",
            "breakbeat", "breaks", "bassline", "hardstyle", "hardcore", "edm", "dance", "electro",
        }, o.DanceGenres);
    }
}
