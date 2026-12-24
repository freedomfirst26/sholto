using Sholto.Data.Transitions;

namespace Sholto.App.Library.SetLists;

/// <summary>A join as saved: the bars are the anchor, the seconds and BPM beside them tell whether the grid moved since.</summary>
public sealed record StoredSetJoin(Guid FromEntryId, Guid ToEntryId, int FromBar, int ToBar, TransitionSettings Settings,
    double FromSec, double ToSec, double FromBpm, double ToBpm, string Note);
