namespace Sholto.Data.SetLists;

/// <summary>Why the set player is not doing the next join itself; <see cref="None"/> when it is.</summary>
public enum SetPlayReason { None, Unplanned, JoinPassed, TookOver, TempoTooFar, NeedsAnalysis, NeedsCheck, SongMissing, DeckBusy, LoadFailed, Refused, SetChanged }
