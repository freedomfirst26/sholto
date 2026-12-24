namespace Sholto.Data.SetLists;

/// <summary>Why the next join of a followed set cannot be queued as planned, why the next song cannot be loaded, or why following
/// stopped; <see cref="None"/> when nothing is in the way.</summary>
public enum SetPlayReason { None, Unplanned, JoinPassed, TookOver, TempoTooFar, NeedsAnalysis, NeedsCheck, SongMissing, DeckBusy, LoadFailed, SetChanged }
