using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Where a saved join lies on today's grids, and what stands in its way.</summary>
public sealed record JoinReading(int FromBar, int ToBar, JoinState State);
