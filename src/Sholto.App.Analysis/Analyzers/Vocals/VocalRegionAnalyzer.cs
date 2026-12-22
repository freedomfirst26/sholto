using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Stems;
using Sholto.Data.Appearance;
using Sholto.Data.Logging;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Analyzers.Vocals;

/// <summary>
/// Turns the isolated vocal stem's layer into a few contiguous "vocals present"
/// regions. Feed it the vocal stem's <see cref="WaveformPeaks"/> (computed by
/// <c>StemAnalysisStage</c>); it returns the spans the deck paints green.
///
/// Thresholds against the stem's OWN peak envelope so a quiet-but-present vocal
/// still registers, drops brief specks, and bridges short gaps — so the result
/// reads as clean rectangles rather than a stipple. Each span is then kept or dropped as a whole by
/// <see cref="IVocalRegionMeter"/>: dropped when the vocal stem is too far below the track (bleed) or too little of it
/// is pitched (hi-hats, stabs, noise).
///
/// Default <see cref="IVocalRegionAnalyzer"/>. Pure computation — no environment/
/// filesystem/clock dependency — instance so a test/Bench harness can substitute
/// a fake; it holds no state of its own.
/// </summary>
public sealed class VocalRegionAnalyzer(IOptions<VocalRegionOptions> options, IVocalRegionMeter meter, ILog log) : IVocalRegionAnalyzer
{
    private readonly VocalRegionOptions _options = options.Value;
    private readonly IVocalRegionMeter _meter = meter;
    private readonly ILog _log = log;

    public IReadOnlyList<VocalRegion> Analyze(WaveformPeaks vocal, StemSamples stems, int channels, int sampleRate)
    {
        var spans = Spans(vocal, sampleRate);
        var kept = new List<VocalRegion>(spans.Count);
        int quiet = 0, unpitched = 0;
        foreach (var span in spans)
        {
            var m = _meter.Measure(stems, channels, sampleRate, span);
            if (m.VocalToMixDb < _options.MinVocalToMixDb) quiet++;
            else if (m.VoicedFraction < _options.MinVoicedFraction) unpitched++;
            else kept.Add(span);
        }
        _log.Info($"vocal regions: kept {kept.Count}, dropped {quiet} quiet, {unpitched} unpitched");
        return kept;
    }

    private List<VocalRegion> Spans(WaveformPeaks vocal, int sampleRate)
    {
        int n = vocal.Max.Length;
        if (n == 0) return [];
        double spp = vocal.SamplesPerPeak / (double)sampleRate;

        float maxE = 0f;
        var energy = new float[n];
        for (int i = 0; i < n; i++)
        {
            float e = MathF.Max(MathF.Abs(vocal.Max[i]), MathF.Abs(vocal.Min[i]));
            energy[i] = e;
            if (e > maxE) maxE = e;
        }
        if (maxE <= 0f) return [];

        float thr = maxE * _options.PresenceThreshold;
        var spans = new List<VocalRegion>();
        int runStart = -1;
        for (int i = 0; i < n; i++)
        {
            bool present = energy[i] > thr;
            if (present && runStart < 0) runStart = i;
            else if (!present && runStart >= 0) { spans.Add(new VocalRegion(runStart * spp, i * spp)); runStart = -1; }
        }
        if (runStart >= 0) spans.Add(new VocalRegion(runStart * spp, n * spp));

        // Bridge short gaps, then drop anything still too short to matter.
        var merged = new List<VocalRegion>();
        foreach (var s in spans)
        {
            if (merged.Count > 0 && s.StartSec - merged[^1].EndSec <= _options.MergeGapSec)
                merged[^1] = new VocalRegion(merged[^1].StartSec, s.EndSec);
            else
                merged.Add(s);
        }
        merged.RemoveAll(s => s.EndSec - s.StartSec < _options.MinSpanSec);
        return merged;
    }
}
