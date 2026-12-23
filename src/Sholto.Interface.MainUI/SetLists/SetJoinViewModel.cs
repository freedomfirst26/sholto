using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>One join on the rail between two rows: its picture, its length and the words behind both. Clicking it opens
/// the join in place (<see cref="IsOpen"/>); the set list keeps at most one open.</summary>
public sealed class SetJoinViewModel(SetJoin join) : INotifyPropertyChanged
{
    private SetJoin _join = join;
    private JoinPanelViewModel? _panel;

    public event PropertyChangedEventHandler? PropertyChanged;

    public SetJoin Join
    {
        get => _join;
        set
        {
            if (_join == value) return;
            _join = value;
            Notify();
            Notify(nameof(Icon));
            Notify(nameof(LengthText));
            Notify(nameof(ShowLength));
            Notify(nameof(Tip));
        }
    }

    /// <summary>The join is open in place: it has a <see cref="Panel"/>.</summary>
    public bool IsOpen => _panel is not null;

    /// <summary>What the open join shows; null while it is closed.</summary>
    public JoinPanelViewModel? Panel
    {
        get => _panel;
        set
        {
            if (_panel == value) return;
            _panel = value;
            Notify();
            Notify(nameof(IsOpen));
            Notify(nameof(ShowLength));
        }
    }

    public SetJoinIcon Icon => _join.State switch
    {
        JoinState.SongMissing => SetJoinIcon.Missing,
        JoinState.NeedsAnalysis => SetJoinIcon.Analyse,
        JoinState.Unplanned => SetJoinIcon.Unplanned,
        JoinState.TempoTooFar => SetJoinIcon.Tempo,
        JoinState.Ready => _join.Style == JoinStyle.Cut ? SetJoinIcon.Cut : SetJoinIcon.Blend,
        _ => SetJoinIcon.Check,
    };

    public string LengthText => _join.LengthBars.ToString(CultureInfo.InvariantCulture);

    /// <summary>The bars beside the picture: only for a join that is ready, and not while it is open.</summary>
    public bool ShowLength => _join.State == JoinState.Ready && !IsOpen;

    public string Tip => _join.State switch
    {
        JoinState.SongMissing => "A song's file is missing",
        JoinState.NeedsAnalysis => "A song needs analysing",
        JoinState.Unplanned => "Not planned",
        JoinState.NeedsCheck => "Check this join: the song's beats have changed since it was planned",
        JoinState.PastEnd => "Check this join: it runs past the end of a song",
        JoinState.Overlaps => "Check this join: it starts before the join before it has ended",
        JoinState.TempoTooFar => "The two tempos are too far apart",
        _ => $"{_join.Style}, {_join.LengthBars} {(_join.LengthBars == 1 ? "bar" : "bars")}",
    };

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
