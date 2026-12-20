using System.ComponentModel;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The Track List as the main view shows it: the source chips, the count, the empty state and the
/// drag-to-reorder gesture. It reads <c>TrackListChanged</c> and sends commands; the App owns the list.</summary>
public interface ITrackListViewModel : INotifyPropertyChanged
{
    /// <summary>The sources in the list, in load order.</summary>
    IReadOnlyList<TrackListSourceChip> Sources { get; }

    /// <summary>Total songs in the list.</summary>
    int Count { get; }

    /// <summary>"67 songs" (or "1 song").</summary>
    string CountText { get; }

    /// <summary>True when the total shows beside the chips: only with several sources, as one chip already says it.</summary>
    bool ShowCountText { get; }

    /// <summary>True when the list holds no songs, so the strip shows its hint.</summary>
    bool IsEmpty { get; }

    /// <summary>True while the name box for "Save as crate" is open.</summary>
    bool IsNamingCrate { get; }

    /// <summary>True when the "Save as crate" button shows: the list has songs and the name box is closed.</summary>
    bool ShowSaveAsCrate { get; }

    /// <summary>The name typed for the new crate; starts as "Session" and today's date.</summary>
    string CrateName { get; set; }

    /// <summary>Open the name box, filled with the default name.</summary>
    void BeginSaveAsCrate();

    /// <summary>Send the save with the typed name and close the box; a blank name sends nothing and keeps it open.</summary>
    void ConfirmSaveAsCrate();

    /// <summary>Close the name box without saving.</summary>
    void CancelSaveAsCrate();

    /// <summary>True while a Track List analysis runs: the analyse button is a stop button with a progress ring.</summary>
    bool IsAnalysing { get; }

    /// <summary>How far round the ring is, 0 to 360 degrees: songs ended (done or failed) over the songs in the run.</summary>
    double AnalyseSweepAngle { get; }

    /// <summary>"12/340" while analysing, otherwise empty.</summary>
    string AnalyseCountText { get; }

    /// <summary>The analyse button's hover title: what a click does now.</summary>
    string AnalyseTip { get; }

    /// <summary>The analyse button was clicked: start the analysis, or stop it while one runs.</summary>
    void ToggleAnalyse();

    /// <summary>Remove the songs only the chip's source brought.</summary>
    void RemoveSource(string sourceKey);

    /// <summary>Remove the song at <paramref name="path"/>; nothing is sent when it is null (no highlighted row).</summary>
    void RemoveSong(string? path);

    /// <summary>The column the list is ordered by (None = manual order), and whether it runs low to high.</summary>
    TrackListSortColumn SortColumn { get; }

    bool SortAscending { get; }

    /// <summary>The arrow (up = ascending, down = descending) the column's header shows; empty for any other column.</summary>
    string ArtistSortMark { get; }
    string TitleSortMark { get; }
    string GenreSortMark { get; }
    string BpmSortMark { get; }
    string KeySortMark { get; }
    string TimeSortMark { get; }
    string RatingSortMark { get; }

    /// <summary>Give the song at <paramref name="path"/> exactly <paramref name="stars"/> stars (0 clears it); nothing is sent when it is null.</summary>
    void RateSong(string? path, int stars);

    /// <summary>Star <paramref name="clicked"/> was clicked on <paramref name="row"/>: an unrated song is rated at once; on a
    /// rated one the first click only arms the change (or a clear, on the current star) and a second click on the same
    /// star within the window commits it (<see cref="IRatingClickConfirm"/>).</summary>
    void ClickStar(TrackRow row, int clicked);

    /// <summary>Drop an armed rating change in any star list (a click elsewhere, Esc, a scroll); true when one was armed.</summary>
    bool CancelPendingRating();

    /// <summary>A header was clicked: sort by that column, or flip its direction when it is already the sort.</summary>
    void SortBy(TrackListSortColumn column);

    /// <summary>True while a row is being dragged.</summary>
    bool IsDragging { get; }

    /// <summary>The gap (0 = above the first row, N = below the last) the drop line sits in while dragging.</summary>
    int DropGap { get; }

    /// <summary>Start dragging the row at <paramref name="fromIndex"/>.</summary>
    void BeginDrag(string path, int fromIndex, int rowCount);

    /// <summary>The pointer is over gap <paramref name="gap"/>, clamped to the rows.</summary>
    void UpdateDrag(int gap);

    /// <summary>Drop: send the move when the row lands somewhere new. Returns whether a command was sent.</summary>
    bool CompleteDrag();

    /// <summary>Abandon the drag without sending anything.</summary>
    void CancelDrag();
}
