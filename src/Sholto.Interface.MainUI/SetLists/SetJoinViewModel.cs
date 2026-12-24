using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>One join on the rail between two rows: its picture, its length and the words behind both. Clicking it opens
/// the join in place (<see cref="IsOpen"/>); the set list keeps at most one open.</summary>
public sealed class SetJoinViewModel(SetJoin join) : INotifyPropertyChanged
{
    private readonly TransitionDeckSettings _everyStem = new(Drums: true, Vocals: true, Instrumental: true);
    private SetJoin _join = join;
    private JoinPanelViewModel? _panel;
    private SetJoinPlay? _play;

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

    /// <summary>What the playing set makes of this join; null while it has nothing to do with it.</summary>
    public SetJoinPlay? Play
    {
        get => _play;
        set
        {
            if (_play == value) return;
            _play = value;
            Notify(nameof(Icon));
            Notify(nameof(ShowLength));
            Notify(nameof(HasCountdown));
            Notify(nameof(ShowNode));
            Notify(nameof(ShowCountdown));
            Notify(nameof(CountdownText));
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
            Notify(nameof(ShowNode));
            Notify(nameof(ShowCountdown));
        }
    }

    public SetJoinIcon Icon => _play?.Icon ?? _join.State switch
    {
        JoinState.SongMissing => SetJoinIcon.Missing,
        JoinState.NeedsAnalysis => SetJoinIcon.Analyse,
        JoinState.Unplanned => SetJoinIcon.Unplanned,
        JoinState.TempoTooFar => SetJoinIcon.Tempo,
        JoinState.Ready => SetJoinIcon.Ready,
        _ => SetJoinIcon.Check,
    };

    public string LengthText => _join.LengthBars.ToString(CultureInfo.InvariantCulture);

    /// <summary>The bars beside the picture: only for a join that is ready and still ahead, and not while it is open.</summary>
    public bool ShowLength => _join.State == JoinState.Ready && !IsOpen && _play is null;

    public bool HasCountdown => _play?.BarsToGo is not null;

    public string CountdownText => _play?.BarsToGo?.ToString(CultureInfo.InvariantCulture) ?? "";

    /// <summary>The closed join is its round picture, or while it counts down the pill with the bars.</summary>
    public bool ShowNode => !IsOpen && !HasCountdown;

    public bool ShowCountdown => !IsOpen && HasCountdown;

    public string Tip => _play?.Tip ?? _join.State switch
    {
        JoinState.SongMissing => "A song's file is missing",
        JoinState.NeedsAnalysis => "A song needs analysing",
        JoinState.Unplanned => "Not planned: the next song would come in on a phrase line",
        JoinState.NeedsCheck => "Check this join: the song's beats have changed since it was planned",
        JoinState.PastEnd => "Check this join: it runs past the end of a song",
        JoinState.Overlaps => "Check this join: it starts before the join before it has ended",
        JoinState.TempoTooFar => "The two tempos are too far apart to match, or only one of the two has its BPM halved or doubled",
        _ => $"Planned: {_join.LengthBars} bars from IN to OUT{(_join.Settings.Length == TransitionLength.Auto ? ", picked by Sholto" : "")}{(MovesStems ? ", with stems" : "")}",
    };

    private bool MovesStems => _join.Settings is var settings && (settings.Out != _everyStem || settings.In != _everyStem);

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
