using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Analyse these songs in the background (beats and key). Command; <see cref="SongAnalysisProgressChanged"/>
/// reports how it goes.</summary>
public readonly record struct AnalyzeSongs(IReadOnlyList<Guid> TrackIds, Origin Origin) : ICommand;
