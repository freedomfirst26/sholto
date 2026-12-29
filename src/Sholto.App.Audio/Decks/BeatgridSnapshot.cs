using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Audio.Decks;

/// <summary>A track's detected grid and the DJ's correction of it, as <see cref="DeckBeatgrid"/> held them.</summary>
internal sealed record BeatgridSnapshot(
    BasicAnalysis? DetectedBasic, Beatgrid Detected, Beatgrid Effective, double? BpmOverride, double OffsetSec, Beatgrid? MatchedGrid, bool IsNudged);
