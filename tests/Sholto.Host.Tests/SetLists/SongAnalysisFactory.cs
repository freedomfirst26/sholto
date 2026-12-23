using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data.Appearance;

namespace Sholto.Host.Tests.SetLists;

/// <summary>Makes the analysis a <see cref="FixtureSong"/> would get: its grid, and peaks as big as a real song's, whose
/// level follows its sections.</summary>
internal sealed class SongAnalysisFactory
{
    private const double FirstDownbeatSec = 0.5;
    private const int SampleRate = 48000;
    private const int SamplesPerPeak = 1024;
    private const int SamplesPerDetailColumn = 320;

    public BasicAnalysis Create(FixtureSong song)
    {
        double barSec = 240 / song.Bpm;
        double durationSec = FirstDownbeatSec + song.Bars * barSec;
        int columns = (int)Math.Ceiling(durationSec * SampleRate / SamplesPerPeak);
        var level = new float[columns];
        foreach (var section in song.Sections())
            Array.Fill(level, Level(section.Kind), Column(section.StartBar), Math.Min(columns, Column(section.EndBar)) - Column(section.StartBar));

        var detail = new byte[(int)(durationSec * SampleRate / SamplesPerDetailColumn)];
        new Random(song.Number).NextBytes(detail);   // real detail does not compress to nothing either
        var peaks = new WaveformPeaks([.. level.Select(l => -l)], level, level, level, level, SamplesPerPeak, SampleRate)
        {
            Detail = new WaveformDetail(detail, detail, detail, SamplesPerDetailColumn, SampleRate),
        };
        var (beats, downbeats) = new Beatgrid(FirstDownbeatSec, 60 / song.Bpm, 4, durationSec).Materialise();
        return new BasicAnalysis(peaks, song.Bpm, beats, downbeats, LoudnessLufs: -9);

        int Column(int bar) => (int)Math.Round((FirstDownbeatSec + bar * barSec) * SampleRate / SamplesPerPeak);
    }

    private float Level(SectionKind kind) => kind switch
    {
        SectionKind.Drop => 1f,
        SectionKind.Build => 0.7f,
        SectionKind.Section => 0.6f,
        SectionKind.Breakdown => 0.5f,
        _ => 0.4f,
    };
}
