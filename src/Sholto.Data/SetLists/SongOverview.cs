namespace Sholto.Data.SetLists;

/// <summary>The band peaks of a whole song, scaled down: 0 to 1, one entry per column.</summary>
public sealed record SongOverview(float[] Low, float[] Mid, float[] High);
