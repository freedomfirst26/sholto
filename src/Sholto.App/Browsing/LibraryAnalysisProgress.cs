namespace Sholto.App.Browsing;

/// <summary>How far a library analysis run is.</summary>
public sealed record LibraryAnalysisProgress(int Done, int Failed, int Total, bool Running);
