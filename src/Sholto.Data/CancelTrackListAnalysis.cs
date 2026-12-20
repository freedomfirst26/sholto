namespace Sholto.Data;

/// <summary>Stop the running Track List analysis: no further songs start. Ignored when none is running.</summary>
public readonly record struct CancelTrackListAnalysis(Origin Origin) : ICommand;
