using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.App.Tests.Segments;

/// <summary>Builds <see cref="BarFeatures"/> directly, section by section, for labeller tests that must not depend on
/// the feature extractor. The named shapes are drum &amp; bass: two-step drums put the kick on beat 1 and the "and" of 3,
/// so a loud bar scores a kick share of 0.5 to 0.75, never the 1.0 of four-to-the-floor.</summary>
internal sealed class SyntheticBarFeaturesBuilder
{
    private readonly List<(int Bars, float Low, float Mid, float High, float Kick, float Bass)> _sections = [];
    private readonly List<(int Bar, float Low, float Mid, float High, float Kick, float Bass)> _bars = [];

    public SyntheticBarFeaturesBuilder Add(int bars, float low, float mid, float high, float kick, float bass)
    {
        _sections.Add((bars, low, mid, high, kick, bass));
        return this;
    }

    /// <summary>Overrides one bar (absolute index) after the sections are laid out, e.g. a drum fill.</summary>
    public SyntheticBarFeaturesBuilder SetBar(int bar, float low, float mid, float high, float kick, float bass)
    {
        _bars.Add((bar, low, mid, high, kick, bass));
        return this;
    }

    /// <summary>A one-bar drum fill inside a drop: the kick and sub stop, the low band and highs dip.</summary>
    public SyntheticBarFeaturesBuilder Fill(int bar) => SetBar(bar, 0.59f, 0.80f, 0.60f, 0.25f, 0.45f);

    public SyntheticBarFeaturesBuilder Silence(int bars) => Add(bars, 0f, 0f, 0f, 0f, 0f);

    /// <summary>Sparse drums and a little sub: well below drop level.</summary>
    public SyntheticBarFeaturesBuilder Intro(int bars) => Add(bars, 0.45f, 0.30f, 0.40f, 0.5f, 0.3f);

    /// <summary>A drum &amp; bass build that keeps its drums and sub but sits below drop level.</summary>
    public SyntheticBarFeaturesBuilder KeptDrumsBuild(int bars) => Add(bars, 0.70f, 0.60f, 0.60f, 0.75f, 0.8f);

    /// <summary>A two-step drop at full level with the given kick share.</summary>
    public SyntheticBarFeaturesBuilder Drop(int bars, float kick = 0.75f) => Add(bars, 1.0f, 0.90f, 0.95f, kick, 1.0f);

    /// <summary>Pads only: no kick, no sub.</summary>
    public SyntheticBarFeaturesBuilder Breakdown(int bars) => Add(bars, 0.10f, 0.60f, 0.30f, 0f, 0f);

    public SyntheticBarFeaturesBuilder Outro(int bars) => Add(bars, 0.45f, 0.30f, 0.30f, 0.5f, 0.3f);

    /// <summary>The features, and one span per added section (kind Section) in bar order.</summary>
    public (BarFeatures Features, IReadOnlyList<SongSection> Spans) Build()
    {
        int total = _sections.Sum(s => s.Bars);
        float[] low = new float[total], mid = new float[total], high = new float[total],
            kick = new float[total], bass = new float[total], flux = new float[total];
        var spans = new List<SongSection>();
        int bar = 0;
        foreach (var s in _sections)
        {
            spans.Add(new SongSection(SectionKind.Section, bar, s.Bars));
            for (int i = bar; i < bar + s.Bars; i++)
            {
                low[i] = s.Low; mid[i] = s.Mid; high[i] = s.High; kick[i] = s.Kick; bass[i] = s.Bass; flux[i] = 0.5f;
            }
            bar += s.Bars;
        }
        foreach (var o in _bars)
        {
            low[o.Bar] = o.Low; mid[o.Bar] = o.Mid; high[o.Bar] = o.High; kick[o.Bar] = o.Kick; bass[o.Bar] = o.Bass;
        }
        return (new BarFeatures(low, mid, high, kick, bass, flux), spans);
    }
}
