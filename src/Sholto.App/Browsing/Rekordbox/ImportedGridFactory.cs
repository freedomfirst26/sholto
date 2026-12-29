using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stores;
using Sholto.App.Library.Rekordbox;
using Sholto.Music;

namespace Sholto.App.Browsing.Rekordbox;

/// <inheritdoc cref="IImportedGridFactory"/>
/// <remarks>Sholto's grid is one anchor and one BPM, so only a steady tempo comes across. The downbeat is found from
/// the first tempo point: it is beat <c>Battito</c> of its bar, so the next beat 1 is <c>(5 − Battito) mod 4</c>
/// beats later.</remarks>
public sealed class ImportedGridFactory(IOptions<RekordboxImportOptions> options) : IImportedGridFactory
{
    private const string FourFour = "4/4";
    private const double MinBpm = 20;
    private const double MaxBpm = 400;

    private readonly double _toleranceBpm = options.Value.ConstantTempoToleranceBpm;

    public ImportedGrid? Create(IReadOnlyList<RekordboxTempo> tempos)
    {
        if (tempos.Count == 0) return null;
        var first = tempos[0];
        if (tempos.Any(t => Math.Abs(t.Bpm - first.Bpm) > _toleranceBpm)) return null;
        if (tempos.Any(t => t.Metro.Trim() != FourFour)) return null;
        if (first.Bpm is < MinBpm or > MaxBpm) return null;

        var period = new BeatRate(first.Bpm).SecondsFor(1);
        var battito = Math.Clamp(first.Battito, 1, CommonTime.BeatsPerBar);
        var beatsToDownbeat = (CommonTime.BeatsPerBar + 1 - battito) % CommonTime.BeatsPerBar;
        return new ImportedGrid(first.Bpm, first.InizioSec + beatsToDownbeat * period);
    }
}
