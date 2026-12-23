using Sholto.Data.Messaging;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The two-click guard on a rated song's stars: an unrated song is rated by one click, a rated one only by
/// a second click on the same star while the first is still armed. One instance is shared by every star list, so
/// at most one change is pending at a time.</summary>
public interface IRatingClickConfirm
{
    /// <summary>True while a change is armed and waiting for its confirming click.</summary>
    bool IsPending { get; }

    /// <summary>Star <paramref name="clicked"/> (1 to 5) was clicked on <paramref name="row"/>: rate it now, arm the
    /// change, or commit the armed one. <paramref name="origin"/> is carried on the command sent.</summary>
    void Click(TrackRow row, int clicked, Origin origin);

    /// <summary>Drop any armed change; the row shows its saved rating again.</summary>
    void Cancel();
}
