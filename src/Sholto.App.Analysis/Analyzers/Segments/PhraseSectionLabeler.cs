namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>Default <see cref="IPhraseSectionLabeler"/>. Two modes. If the track has real
/// drops (kick and bass on, low and high at the sustained maximum, right after a release,
/// covering no more than <see cref="PhraseSectionOptions.MaxDropShare"/> of the track) it
/// labels Drop / Build / Breakdown / Intro / Outro around them. Otherwise it never says Drop:
/// repeating blocks become Verse / Chorus by relative loudness, the rest neutral Section.
/// A dance genre (<see cref="PhraseSectionOptions.DanceGenres"/>) never gets Verse / Chorus:
/// without drops it keeps Intro / Outro and the neutral Section, and a loud run with no
/// release before it is still a Drop, and a section below drop-level energy counts as a release.
/// Short drum fills inside a drop are read as the drop around them (<see cref="PhraseSectionOptions.FillMaxBars"/>),
/// and after a drop a section without kick or bass is a Breakdown unless its high band rises steadily
/// (<see cref="PhraseSectionOptions.SustainedRiseShare"/>): a Build is a sustained rise, not one late lift.</summary>
public sealed class PhraseSectionLabeler(PhraseSectionOptions options) : IPhraseSectionLabeler
{
    private readonly PhraseSectionOptions _options = options;

    private readonly record struct Stats(float Low, float Mid, float High, float Kick, float Bass, float HighRise, float EarlyRise, float Loudness);

    public IReadOnlyList<SongSection> Label(BarFeatures f, IReadOnlyList<SongSection> spans, string genre)
    {
        bool dance = IsDance(genre);
        int n = spans.Count;
        if (n == 0) return [];
        var healed = HealFills(f);
        var stats = spans.Select(s => StatsOf(healed, s)).ToArray();
        var kinds = new SectionKind[n];

        bool[] drop = FindDrops(stats, dance, out bool[] loudRun);
        int audible = spans.Sum(s => s.Bars);
        int dropBars = Enumerable.Range(0, n).Where(i => drop[i]).Sum(i => spans[i].Bars);
        bool dropMode = dropBars > 0 && dropBars <= _options.MaxDropShare * audible;

        if (dropMode)
        {
            LabelAroundDrops(stats, drop, loudRun, dance, kinds);
            ExtendBuilds(stats, healed, spans, kinds);
        }
        else LabelWithoutDrops(stats, dance, kinds);

        return spans.Select((s, i) => new SongSection(kinds[i], s.StartBar, s.Bars)).ToArray();
    }

    /// <summary>True when <paramref name="genre"/> contains one of the dance genre tags, compared on
    /// lower-case letters and digits only.</summary>
    private bool IsDance(string genre)
    {
        string g = Normalise(genre);
        return g.Length > 0 && _options.DanceGenres.Any(d => Normalise(d) is { Length: > 0 } tag && g.Contains(tag, StringComparison.Ordinal));
    }

    private string Normalise(string text) => new(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private Stats StatsOf(BarFeatures f, SongSection s)
    {
        float Mean(float[] a, int from, int to)
        {
            to = Math.Min(to, a.Length);
            if (to <= from) return 0;
            float sum = 0; for (int i = from; i < to; i++) sum += a[i];
            return sum / (to - from);
        }
        int a0 = s.StartBar, a1 = Math.Min(s.EndBar, f.Bars);
        int third = Math.Max(1, (a1 - a0) / 3);
        float first = Mean(f.High, a0, a0 + third);
        float rise = Mean(f.High, a1 - third, a1) - first;
        float early = Mean(f.High, a0 + third, Math.Max(a0 + third + 1, a1 - third)) - first;
        float low = Mean(f.Low, a0, a1), mid = Mean(f.Mid, a0, a1), high = Mean(f.High, a0, a1);
        return new Stats(low, mid, high, Mean(f.Kick, a0, a1), Mean(f.Bass, a0, a1), rise, early, (low + mid + high) / 3f);
    }

    /// <summary>A copy of <paramref name="f"/> in which every run of at most <see cref="PhraseSectionOptions.FillMaxBars"/>
    /// bars below drop level, with a drop-level bar on each side, takes the mean of those two bars: a drum fill
    /// inside a drop then neither pulls its span below drop level nor fakes a high-band rise.</summary>
    private BarFeatures HealFills(BarFeatures f)
    {
        int bars = f.Bars;
        if (_options.FillMaxBars <= 0 || bars < 3) return f;
        float[] low = (float[])f.Low.Clone(), mid = (float[])f.Mid.Clone(), high = (float[])f.High.Clone(),
            kick = (float[])f.Kick.Clone(), bass = (float[])f.Bass.Clone();
        bool Full(int b) => f.Low[b] >= _options.DropLowLevel && f.Bass[b] >= _options.DropBassMin;
        for (int b = 1; b < bars - 1; b++)
        {
            if (Full(b) || !Full(b - 1)) continue;
            int end = b; while (end < bars && !Full(end)) end++;
            if (end < bars && end - b <= _options.FillMaxBars)
            {
                foreach (var (src, dst) in new[] { (f.Low, low), (f.Mid, mid), (f.High, high), (f.Kick, kick), (f.Bass, bass) })
                {
                    float fill = (src[b - 1] + src[end]) / 2f;
                    for (int k = b; k < end; k++) dst[k] = fill;
                }
            }
            b = end;
        }
        return f with { Low = low, Mid = mid, High = high, Kick = kick, Bass = bass };
    }

    /// <summary>Candidate drops grouped into runs; a run is a Drop only if a release precedes it: the
    /// section before lacks kick or bass or rises, or, for dance music, is not at drop-level energy
    /// (a drum & bass build keeps its drums and sub; a pop verse before a louder chorus is no release).
    /// <paramref name="loudRun"/> marks candidates that failed the release test.</summary>
    private bool[] FindDrops(Stats[] st, bool dance, out bool[] loudRun)
    {
        int n = st.Length;
        var cand = new bool[n];
        for (int i = 0; i < n; i++)
            cand[i] = st[i].Kick >= _options.DropKickMin && st[i].Bass >= _options.DropBassMin
                && st[i].Low >= _options.DropLowLevel && st[i].High >= (dance ? _options.DanceDropHighLevel : _options.DropHighLevel)
                && !(_options.RisingExcludesDrop && st[i].HighRise >= _options.RisingHigh);
        var drop = new bool[n];
        loudRun = new bool[n];
        for (int i = 0; i < n;)
        {
            if (!cand[i]) { i++; continue; }
            int j = i; while (j < n && cand[j]) j++;
            bool release = i > 0 && ((dance && !DropLevel(st[i - 1]))
                || st[i - 1].Kick < _options.ReleaseMax || st[i - 1].Bass < _options.ReleaseMax
                || st[i - 1].HighRise >= _options.RisingHigh);
            for (int k = i; k < j; k++) { drop[k] = release; loudRun[k] = !release; }
            i = j;
        }
        return drop;
    }

    /// <summary>Low and high both at drop level.</summary>
    private bool DropLevel(Stats s) => s.Low >= _options.DropLowLevel && s.High >= _options.DropHighLevel;

    private void LabelAroundDrops(Stats[] st, bool[] drop, bool[] loudRun, bool dance, SectionKind[] kinds)
    {
        int n = st.Length;
        bool dropBefore = false;
        for (int i = 0; i < n; i++)
        {
            bool nextDrop = i + 1 < n && drop[i + 1];
            if (drop[i]) { kinds[i] = SectionKind.Drop; dropBefore = true; continue; }
            if (dance && i > 0 && i < n - 1 && kinds[i - 1] == SectionKind.Drop && !loudRun[i]
                && st[i].Kick >= _options.BuildKickMin && st[i].Bass >= _options.DropBassMin && st[i].Low >= _options.DropLowLevel)
            {
                kinds[i] = SectionKind.Drop;   // the drop continues while low and sub stay at drop level
                continue;
            }
            if (loudRun[i]) { kinds[i] = dance ? SectionKind.Drop : SectionKind.Chorus; dropBefore |= dance; continue; }

            bool released = st[i].Kick < _options.BuildKickMin || st[i].Bass < _options.ReleaseMax;
            bool sustained = st[i].EarlyRise >= _options.SustainedRiseShare * _options.RisingHigh;
            bool rising = st[i].HighRise >= _options.RisingHigh && (!(dropBefore && released) || sustained);
            bool building = st[i].Kick >= _options.BuildKickMin || rising;
            if (i == 0)
                kinds[i] = nextDrop && st[i].HighRise >= _options.RisingHigh ? SectionKind.Build : SectionKind.Intro;
            else if (i == n - 1)
                kinds[i] = SectionKind.Outro;
            else if (nextDrop && building)
                kinds[i] = SectionKind.Build;
            else if (dropBefore && released)
                kinds[i] = SectionKind.Breakdown;
            else
                kinds[i] = SectionKind.Section;
        }
    }

    /// <summary>Each Build reaches back over the earlier Section / Breakdown spans that are part of the same riser:
    /// released bass, a high band within <see cref="PhraseSectionOptions.BuildExtendHighMargin"/> of the Build's, and no
    /// energy step at the boundary.</summary>
    private void ExtendBuilds(Stats[] st, BarFeatures healed, IReadOnlyList<SongSection> spans, SectionKind[] kinds)
    {
        for (int i = 1; i < kinds.Length; i++)
        {
            if (kinds[i] != SectionKind.Build || kinds[i - 1] == SectionKind.Build) continue;
            for (int j = i - 1; j > 0
                && kinds[j] is SectionKind.Section or SectionKind.Breakdown
                && st[j].Bass < _options.ReleaseMax
                && st[j].High >= st[i].High - _options.BuildExtendHighMargin
                && Step(healed, spans[j + 1].StartBar) < _options.KeepStepLevel; j--)
                kinds[j] = SectionKind.Build;
        }
    }

    /// <summary>Largest change in low, bass, loudness or high between the phrase before <paramref name="bar"/> and the phrase from it.</summary>
    private float Step(BarFeatures f, int bar)
    {
        int p = _options.PhraseBars;
        int b0 = Math.Max(0, bar - p), a1 = Math.Min(f.Bars, bar + p);
        if (bar <= b0 || a1 <= bar) return 0f;
        float Mean(Func<int, float> v, int from, int to)
        {
            float sum = 0; for (int i = from; i < to; i++) sum += v(i);
            return sum / (to - from);
        }
        float Delta(Func<int, float> v) => MathF.Abs(Mean(v, bar, a1) - Mean(v, b0, bar));
        return new[] { Delta(i => f.Low[i]), Delta(i => f.Bass[i]), Delta(f.Loudness), Delta(i => f.High[i]) }.Max();
    }

    private void LabelWithoutDrops(Stats[] st, bool dance, SectionKind[] kinds)
    {
        int n = st.Length;
        Array.Fill(kinds, SectionKind.Section);
        if (n < 2) return;

        float loudest = st.Max(s => s.Loudness);
        int lo = 0, hi = n;
        if (st[0].Loudness < _options.IntroOutroLevel * loudest) { kinds[0] = SectionKind.Intro; lo = 1; }
        if (n > 2 && st[n - 1].Loudness < _options.IntroOutroLevel * loudest) { kinds[n - 1] = SectionKind.Outro; hi = n - 1; }
        if (dance) return;   // Verse / Chorus mean nothing in dance music; the rest stays neutral.

        // Greedy clustering of the remaining sections by feature distance.
        var cluster = new int[n]; Array.Fill(cluster, -1);
        var heads = new List<int>();
        for (int i = lo; i < hi; i++)
        {
            int found = heads.FindIndex(h => Distance(st[h], st[i]) <= _options.RepeatDistance);
            if (found < 0) { heads.Add(i); found = heads.Count - 1; }
            cluster[i] = found;
        }
        var repeating = Enumerable.Range(0, heads.Count)
            .Where(c => Enumerable.Range(lo, hi - lo).Count(i => cluster[i] == c) >= 2).ToList();
        if (repeating.Count == 0) return;

        float Loud(int c) => Enumerable.Range(lo, hi - lo).Where(i => cluster[i] == c).Average(i => st[i].Loudness);
        int chorus = repeating.OrderByDescending(Loud).First();
        float median = st.Skip(lo).Take(hi - lo).Select(s => s.Loudness).OrderBy(x => x).ElementAt((hi - lo) / 2);
        for (int i = lo; i < hi; i++)
        {
            if (!repeating.Contains(cluster[i])) continue;
            bool isChorus = cluster[i] == chorus && (repeating.Count > 1 || Loud(chorus) >= median);
            kinds[i] = isChorus ? SectionKind.Chorus : SectionKind.Verse;
        }
    }

    private float Distance(Stats a, Stats b) => new[]
    {
        MathF.Abs(a.Low - b.Low), MathF.Abs(a.Mid - b.Mid), MathF.Abs(a.High - b.High),
        MathF.Abs(a.Kick - b.Kick), MathF.Abs(a.Bass - b.Bass),
    }.Max();
}
