using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Stores;
using Sholto.App.Decks;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Library;
using Sholto.Data.SetLists;
using Sholto.Data.VocalClash;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISongProfileFactory"/>
/// <remarks>The grid numbers and sections are the ones a deck publishes for the same track
/// (<see cref="DeckSectionsChanged"/>). A song whose analysis found no beat has no bars to join on, so it is
/// <see cref="SongProfileState.Failed"/>.</remarks>
public sealed class SongProfileFactory(ISectionLayoutFactory layouts, IBarFeatureExtractor bars, IVocalRegionsFactory vocals)
    : ISongProfileFactory
{
    private const int MinEnergy = 1;
    private const int MaxEnergy = 10;

    // Keeps a vocal that ends exactly on a bar line from spilling into the next bar by rounding.
    private const double BarLineTolerance = 1e-6;

    private readonly ISectionLayoutFactory _layouts = layouts;
    private readonly IBarFeatureExtractor _bars = bars;
    private readonly IVocalRegionsFactory _vocals = vocals;

    public SongProfile Create(TrackSummary song, BasicAnalysis adjusted, IReadOnlyList<VocalRegion>? detected, IReadOnlyList<VocalRegionChange> edits)
    {
        var layout = _layouts.Create(adjusted);
        var grid = layout.Grid;
        var profile = new SongProfile(song.TrackId, SongProfileState.Failed)
        {
            FilePath = song.FilePath,
            Title = song.Title,
            Artist = song.Artist,
            DurationSec = song.Duration.TotalSeconds,
            Key = song.MusicalKey,
        };
        if (grid.IsEmpty) return profile;

        int totalBars = (int)(grid.DurationSec / grid.BarPeriodSec);   // as DeckEventPublisher counts them
        return profile with
        {
            State = SongProfileState.Ready,
            DurationSec = grid.DurationSec,
            Bpm = adjusted.Bpm,
            BpmMultiplier = song.BpmMultiplier,
            LoudnessLufs = adjusted.LoudnessLufs,
            FirstDownbeatSec = grid.FirstDownbeatSec,
            BarPeriodSec = grid.BarPeriodSec,
            TotalBars = totalBars,
            PhraseGrid = new DeckPhraseGrid(layout.Phrases.PhaseBar, layout.Phrases.PhraseBars),
            Sections = Sections(layout, adjusted),
            VocalBars = detected is null ? null : VocalBars(_vocals.Create(detected, edits), grid, totalBars),
        };
    }

    private SongProfileSection[] Sections(SectionLayout layout, BasicAnalysis adjusted)
    {
        if (layout.Sections.Count == 0) return [];
        var features = _bars.Extract(adjusted.Peaks, layout.Grid, adjusted.Peaks.SampleRate);
        var loudness = layout.Sections.Select(section => MeanLoudness(features, section)).ToArray();
        double loudest = loudness.Max();
        return layout.Sections.Select((section, i) => new SongProfileSection(
            Enum.Parse<DeckSectionKind>(section.Kind.ToString()), section.StartBar, section.Bars, Energy(loudness[i], loudest))).ToArray();
    }

    private double MeanLoudness(BarFeatures features, SongSection section)
    {
        int first = Math.Max(0, section.StartBar), end = Math.Min(features.Bars, section.EndBar);
        if (end <= first) return 0;
        double sum = 0;
        for (int bar = first; bar < end; bar++) sum += features.Loudness(bar);
        return sum / (end - first);
    }

    private int Energy(double loudness, double loudest) => loudest <= 0
        ? MinEnergy
        : Math.Clamp((int)Math.Round(loudness / loudest * MaxEnergy, MidpointRounding.AwayFromZero), MinEnergy, MaxEnergy);

    /// <summary>The vocals in whole bars, each bar they touch counted, spans that touch joined. Vocals before the first
    /// downbeat or past the last whole bar have no bar and are left out.</summary>
    private List<BarSpan> VocalBars(IReadOnlyList<VocalRegion> regions, Beatgrid grid, int totalBars)
    {
        var spans = new List<BarSpan>();
        foreach (var region in regions.OrderBy(region => region.StartSec))
        {
            int start = Math.Max(0, (int)Math.Floor(BarAt(region.StartSec, grid) + BarLineTolerance));
            int end = Math.Min(totalBars, (int)Math.Ceiling(BarAt(region.EndSec, grid) - BarLineTolerance));
            if (end <= start) continue;
            if (spans.Count > 0 && start <= spans[^1].StartBar + spans[^1].Bars)
            {
                var last = spans[^1];
                spans[^1] = last with { Bars = Math.Max(last.Bars, end - last.StartBar) };
            }
            else
            {
                spans.Add(new BarSpan(start, end - start));
            }
        }
        return spans;
    }

    private double BarAt(double seconds, Beatgrid grid) => (seconds - grid.FirstDownbeatSec) / grid.BarPeriodSec;
}
