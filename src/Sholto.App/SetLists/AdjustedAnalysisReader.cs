using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="IAdjustedAnalysisReader"/>
/// <remarks>Repeats what a deck does when a track's analysis lands (<c>DeckBeatgrid.SetDetectedBasic</c>): the DJ's saved
/// correction, else the grid an import stored, else the detected grid. Unlike the deck it saves nothing. Bars counted
/// here must be the bars a deck counts, so a change there belongs here too.</remarks>
public sealed class AdjustedAnalysisReader(ISetListStoreHolder stores) : IAdjustedAnalysisReader
{
    // The deck's own tolerance: an imported tempo this close to the detected one is no override.
    private const double SameBpmTolerance = 1e-6;

    private readonly ISetListStoreHolder _stores = stores;

    public async Task<BasicAnalysis?> ReadAsync(string filePath)
    {
        if (_stores.Current is not { } stores) return null;
        if (await stores.Analyses.TryGetAsync(filePath) is not { } basic) return null;
        if (basic.Bpm <= 0) return basic;   // no grid to correct

        var detected = new Beatgrid(basic.BeatTimes, basic.DownbeatTimes, basic.Bpm, 0.0);
        double? bpmOverride = null;
        double offsetSec = 0;
        if (await stores.Grids.TryGetAsync(filePath, BeatgridAnalyzer.GridVersion) is { } saved)
        {
            (bpmOverride, offsetSec) = saved;
        }
        else if (await stores.Grids.TryGetImportedAsync(filePath) is { } imported)
        {
            bpmOverride = Math.Abs(imported.Bpm - detected.Bpm) < SameBpmTolerance ? null : imported.Bpm;
            offsetSec = imported.DownbeatSec - detected.AnchorSec;
        }

        // As the deck: a correction that leaves no grid at all is not applied.
        return Adjusted(basic, detected, bpmOverride, offsetSec) ?? Adjusted(basic, detected, null, 0) ?? basic;
    }

    /// <summary>The analysis on the corrected grid, or null when that grid has no downbeats.</summary>
    private BasicAnalysis? Adjusted(BasicAnalysis basic, Beatgrid detected, double? bpmOverride, double offsetSec)
    {
        // The audio's own length, not the file tag's.
        double durationSec = basic.Peaks.Min.Length * basic.Peaks.SecondsPerPeak;
        var (beats, downbeats) = basic.AdjustedGrid(detected, bpmOverride, offsetSec, durationSec).Materialise();
        if (downbeats.Length == 0) return null;
        return basic with { Bpm = bpmOverride ?? detected.Bpm, BeatTimes = beats, DownbeatTimes = downbeats };
    }
}
