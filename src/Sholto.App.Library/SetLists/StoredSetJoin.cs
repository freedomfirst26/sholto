using Sholto.Data.SetLists;

namespace Sholto.App.Library.SetLists;

/// <summary>A join as saved: the bars are the anchor, the seconds and BPM beside them tell whether the grid moved since.</summary>
public sealed record StoredSetJoin(Guid FromEntryId, Guid ToEntryId, int FromBar, int ToBar, int LengthBars, JoinStyle Style,
    double FromSec, double ToSec, double FromBpm, double ToBpm, string Note);
