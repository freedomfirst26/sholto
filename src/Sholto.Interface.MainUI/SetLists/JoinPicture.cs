using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>All that the drawing of an open join shows. The axis starts at <paramref name="AxisFromBar"/> of the outgoing
/// song and is <paramref name="AxisBars"/> long; the incoming song lies under it so that both windows meet. A song that
/// cannot be drawn is null, and then there is no window.</summary>
public sealed record JoinPicture(SongProfile? From, SongProfile? To, SongOverview? FromWave, SongOverview? ToWave,
    JoinWindow Window, JoinStyle Style, int AxisFromBar, int AxisBars)
{
    public bool HasWindow => From is not null && To is not null;

    /// <summary>The bar of the incoming song at the left edge.</summary>
    public int AxisToBar => Window.ToBar - (Window.FromBar - AxisFromBar);
}
