using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Music;
using Sholto.App.Storage.Labelled;

namespace Sholto.Interface.Bench.Phrases;

/// <inheritdoc cref="IPhrasesCommand"/>
public sealed class PhrasesCommand(
    ILabelledTrackReader reader,
    IAdjustedAnalysisFactory adjusted,
    IPhraseSectionAnalyzer analyzer,
    IPhraseTrackResultFactory results,
    IPhraseMetricsCalculator metrics,
    IPhraseReportFormatter formatter,
    TextWriter output) : IPhrasesCommand
{
    private const string DefaultCrate = "phrase-truth";

    private readonly ILabelledTrackReader _reader = reader;
    private readonly IAdjustedAnalysisFactory _adjusted = adjusted;
    private readonly IPhraseSectionAnalyzer _analyzer = analyzer;
    private readonly IPhraseTrackResultFactory _results = results;
    private readonly IPhraseMetricsCalculator _metrics = metrics;
    private readonly IPhraseReportFormatter _formatter = formatter;
    private readonly TextWriter _output = output;

    public int Run(string[] args)
    {
        string crate = DefaultCrate;
        string? db = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--crate" && i + 1 < args.Length) crate = args[++i];
            else if (args[i] == "--db" && i + 1 < args.Length) db = args[++i];
            else throw new ArgumentException("usage: phrases [--crate NAME] [--db PATH]");
        }

        var tracks = _reader.ReadCrate(db ?? _reader.DefaultDbPath(), crate);
        var measured = new List<PhraseTrackResult>();
        foreach (var track in tracks)
        {
            if (track.MarkerSecs.Count == 0) { Skip(track, "no Memory markers (press M on each section change)"); continue; }
            var basic = _adjusted.Create(track);
            if (basic is null) { Skip(track, "no cached analysis (load it on a deck once)"); continue; }

            var grid = GridOf(basic);
            if (grid.IsEmpty) { Skip(track, "empty beat grid"); continue; }

            var analysis = _analyzer.Analyze(basic.Peaks, grid, basic.Peaks.SampleRate, MusicStyle.Unknown);
            var result = _results.Create(track.Title, grid, track.MarkerSecs, analysis);
            measured.Add(result);
            _output.Write(_formatter.FormatTrack(result));
            _output.WriteLine();
        }

        _output.Write(_formatter.FormatMetrics(_metrics.Compute(measured)));
        return measured.Count == 0 ? 1 : 0;
    }

    /// <summary>The constant-spacing grid behind the analysis arrays, as long as the peaks (the track).</summary>
    /// <remarks>Mirrors SectionLayoutFactory.GridOf, so the grid matches a deck's.</remarks>
    private Beatgrid GridOf(BasicAnalysis basic) =>
        new(basic.BeatTimes, basic.DownbeatTimes, basic.Bpm,
            basic.Peaks.Min.Length * basic.Peaks.SecondsPerPeak);

    private void Skip(LabelledTrack track, string reason) => _output.WriteLine($"-- skipped {track.Title}: {reason}");
}
