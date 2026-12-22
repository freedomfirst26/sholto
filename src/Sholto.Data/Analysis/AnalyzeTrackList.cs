using Sholto.Data.Messaging;

namespace Sholto.Data.Analysis;

/// <summary>Analyse beats and key for every song in the Track List that the catalog knows and that is not analysed
/// yet, a few at a time in the background (the analyse button in the Track List header). Ignored while a Track List
/// analysis is already running. The App answers with <see cref="TrackListAnalysisProgressChanged"/>.</summary>
public readonly record struct AnalyzeTrackList(Origin Origin) : ICommand;
