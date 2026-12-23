using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Storage.Labelled;

namespace Sholto.Interface.Bench.Phrases;

/// <inheritdoc cref="IAdjustedAnalysisFactory"/>
/// <remarks>As <c>DeckBeatgrid.RegenerateGrid</c>, over the same <see cref="BasicAnalysis.AdjustedGrid"/>: detected grid, optional BPM override, shift by the saved offset, bounded
/// by the track length, then materialised back into the analysis arrays that <c>SectionLayoutFactory</c> reads.</remarks>
public sealed class AdjustedAnalysisFactory : IAdjustedAnalysisFactory
{
    public BasicAnalysis? Create(LabelledTrack track)
    {
        var basic = track.Analysis;
        if (basic is null || basic.Bpm <= 0) return basic;

        var detected = new Beatgrid(basic.BeatTimes, basic.DownbeatTimes, basic.Bpm, 0.0);
        bool adjusted = track.AdjustmentGridVersion == BeatgridAnalyzer.GridVersion;
        double? bpmOverride = adjusted ? track.BpmOverride : null;
        double offsetSec = adjusted ? track.OffsetSec : 0.0;

        var effective = basic.AdjustedGrid(detected, bpmOverride, offsetSec, track.DurationSec);
        var (beats, downbeats) = effective.Materialise();
        if (downbeats.Length == 0) return basic;
        return basic with { Bpm = bpmOverride ?? detected.Bpm, BeatTimes = beats, DownbeatTimes = downbeats };
    }
}
