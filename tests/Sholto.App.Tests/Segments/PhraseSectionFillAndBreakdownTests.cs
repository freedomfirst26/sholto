using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Music;

namespace Sholto.App.Tests.Segments;

/// <summary>Drum fills inside a drop and breakdowns that lift at the end, from synthetic bar features
/// (Kasra, Limmz - No Mention: DROP 32 | BUILD 8 | DROP 24 around a one-bar fill, and its breakdown labelled BUILD 16).</summary>
public sealed class PhraseSectionFillAndBreakdownTests
{
    private SectionKind[] Kinds(SyntheticBarFeaturesBuilder b, MusicStyle style, PhraseSectionOptions? options = null)
    {
        var (features, spans) = b.Build();
        return new PhraseSectionLabeler(options ?? new PhraseSectionOptions()).Label(features, spans, style).Select(s => s.Kind).ToArray();
    }

    /// <summary>Intro 16, breakdown 16, then a 64-bar drop (bars 32-96) cut 24 | 8 | 32 the way the analyzer
    /// over-splits around a fill, with a one-bar fill at drop bar 31 (bar 63, inside the 8-bar span), then outro 16.</summary>
    private SyntheticBarFeaturesBuilder DropWithFill(int fillBar = 63) => new SyntheticBarFeaturesBuilder()
        .Intro(16).Breakdown(16).Drop(24).Drop(8).Drop(32).Outro(16).Fill(fillBar);

    [Theory]
    [InlineData(MusicStyle.Dance)]
    [InlineData(MusicStyle.Unknown)]
    public void SixtyFourBarDrop_WithAOneBarFillAtBar31_IsOneDrop(MusicStyle style)
    {
        var kinds = Kinds(DropWithFill(), style);

        Assert.Equal([SectionKind.Drop, SectionKind.Drop, SectionKind.Drop], kinds[2..5]);
    }

    [Fact]
    public void FillAtTheFirstBarOfASpan_StaysDrop()
    {
        var kinds = Kinds(DropWithFill(fillBar: 56), MusicStyle.Dance);

        Assert.Equal([SectionKind.Drop, SectionKind.Drop, SectionKind.Drop], kinds[2..5]);
    }

    [Fact]
    public void TwoBarFill_StaysDrop()
    {
        var b = DropWithFill().Fill(62);

        Assert.Equal([SectionKind.Drop, SectionKind.Drop, SectionKind.Drop], Kinds(b, MusicStyle.Dance)[2..5]);
    }

    [Fact]
    public void WithoutFillHealing_TheDropStillContinuesOverTheFill()
    {
        // With fill healing off, a fill opening the 8-bar span reads as a rising high band, so the span is no Drop
        // candidate; the drop still continues over it while low and sub stay at drop level.
        var kinds = Kinds(DropWithFill(fillBar: 56), MusicStyle.Dance, new PhraseSectionOptions { FillMaxBars = 0 });

        Assert.Equal(SectionKind.Drop, kinds[3]);
    }

    [Fact]
    public void FourBarDip_IsNoFill_AndStaysOutOfTheDrop()
    {
        var b = DropWithFill();
        for (int bar = 58; bar < 62; bar++) b.Fill(bar);

        Assert.NotEqual(SectionKind.Drop, Kinds(b, MusicStyle.Dance)[3]);
    }

    /// <summary>Intro 16, breakdown 16, drop 32, a 16-bar breakdown without kick or sub whose highs sit low and
    /// then lift over its last bars (shape given per bar), drop 32, outro 16.</summary>
    private SyntheticBarFeaturesBuilder DropBreakdownDrop(Func<int, float> high)
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).Breakdown(16).Drop(32).Breakdown(16).Drop(32).Outro(16);
        for (int i = 0; i < 16; i++) b.SetBar(64 + i, 0.10f, 0.60f, high(i), 0.05f, 0.05f);
        return b;
    }

    [Theory]
    [InlineData(MusicStyle.Dance)]
    [InlineData(MusicStyle.Unknown)]
    public void Drop_Breakdown16_ThenDrop_ReadsDropBreakdownDrop(MusicStyle style)
    {
        // Highs low for 12 bars, then lifting into the drop: energy and bass fell, then rose.
        var kinds = Kinds(DropBreakdownDrop(i => i < 12 ? 0.10f : 0.10f + 0.2f * (i - 11)), style);

        Assert.Equal([SectionKind.Drop, SectionKind.Breakdown, SectionKind.Drop], kinds[2..5]);
    }

    [Fact]
    public void WithoutTheSustainedRiseRule_TheLateLiftingBreakdownIsABuild()
    {
        // The fixture reproduces the bug: any rise from first to last third made this breakdown a Build.
        var kinds = Kinds(DropBreakdownDrop(i => i < 12 ? 0.10f : 0.10f + 0.2f * (i - 11)), MusicStyle.Dance,
            new PhraseSectionOptions { SustainedRiseShare = 0f });

        Assert.Equal(SectionKind.Build, kinds[3]);
    }

    [Fact]
    public void Drop_FlatBreakdown_ThenDrop_ReadsDropBreakdownDrop()
    {
        var kinds = Kinds(DropBreakdownDrop(_ => 0.15f), MusicStyle.Dance);

        Assert.Equal([SectionKind.Drop, SectionKind.Breakdown, SectionKind.Drop], kinds[2..5]);
    }

    [Fact]
    public void SteadyRiseAfterADrop_IsStillABuild()
    {
        // No kick or sub, but the highs climb the whole 16 bars: a riser into the drop.
        var kinds = Kinds(DropBreakdownDrop(i => 0.10f + 0.05f * i), MusicStyle.Dance);

        Assert.Equal(SectionKind.Build, kinds[3]);
    }
}
