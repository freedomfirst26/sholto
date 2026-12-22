using Sholto.Data.Messaging;

namespace Sholto.Data.Analysis;

/// <summary>Stop the running Track List analysis: no further songs start. Ignored when none is running.</summary>
public readonly record struct CancelTrackListAnalysis(Origin Origin) : ICommand;
