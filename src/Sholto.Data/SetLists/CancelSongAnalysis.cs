using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Stop the run <see cref="AnalyzeSongs"/> started. Command.</summary>
public readonly record struct CancelSongAnalysis(Origin Origin) : ICommand;
