using Sholto.App.Analysis;
using Sholto.Data.VocalClash;

namespace Sholto.App.Audio.Loading;

/// <summary>A track's analysis and its detected vocal bars, as <see cref="TrackAnalysisRun"/> held them.</summary>
internal sealed record AnalysisSnapshot(TrackAnalysis Analysis, IReadOnlyList<VocalRegion> DetectedVocals, string? VocalsPath);
