namespace Sholto.Data.SetLists;

/// <summary>What stands in the way of a join, worst first: the state shown is the first that applies, reading down.
/// <see cref="Ready"/> means nothing does.</summary>
public enum JoinState { SongMissing, NeedsAnalysis, Unplanned, NeedsCheck, PastEnd, Overlaps, TempoTooFar, Ready }
