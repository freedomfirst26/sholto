using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.SetLists;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>One song's row in the open set, with the join to the next song. It keeps its place's id for life, so an edit
/// moves and updates rows instead of rebuilding them.</summary>
public sealed class SetSongRowViewModel(Guid entryId, IThemeContext theme, ISongOverviewCache overviews) : INotifyPropertyChanged
{
    private const double SmallestShownBpmStep = 0.05;   // less shows as 0.0

    private readonly IThemeContext _theme = theme;
    private SongProfile _song = new(Guid.Empty, SongProfileState.Unknown);
    private SetJoinViewModel? _join;
    private SetJoin? _arriving;
    private int _number;
    private double _bpmStep;

    public event PropertyChangedEventHandler? PropertyChanged;

    public Guid EntryId { get; } = entryId;

    public SongProfile Song => _song;

    /// <summary>Where the row's strip gets the song's picture.</summary>
    public ISongOverviewCache Overviews { get; } = overviews;

    /// <summary>The song's beats, sections and waveform are known.</summary>
    public bool IsAnalysed => _song.State == SongProfileState.Ready;

    public bool IsFileMissing => _song.State == SongProfileState.FileMissing;

    /// <summary>Why there is no picture of the song.</summary>
    public string NotAnalysedTip => _song.State switch
    {
        SongProfileState.FileMissing => "The song's file is missing",
        SongProfileState.Analyzing => "The song is being analysed",
        SongProfileState.Failed => "The song could not be analysed",
        _ => "The song needs analysing",
    };

    /// <summary>The join to the next song; null on the last row.</summary>
    public SetJoinViewModel? Join => _join;

    /// <summary>The join from the song before; null on the first row.</summary>
    public SetJoin? Arriving => _arriving;

    public bool HasJoin => _join is not null;

    /// <summary>The song's place in the set, from 1.</summary>
    public int Number => _number;

    public bool IsFirst => _number == 1;

    /// <summary>Paints each row over the ones below it, so a join's picture, which straddles two rows, stays whole.</summary>
    public int PaintOrder => -_number;

    public string Title => _song.Title;
    public string Artist => _song.Artist;
    public string BpmText => PlayedBpm(_song) is > 0 and var bpm ? bpm.ToString("F1", CultureInfo.InvariantCulture) : "";
    public string? KeyText => _song.Key?.ToCamelot();
    public IBrush KeyBrush => _song.Key is { } key ? _theme.Current.CamelotPalette.KeyBrush(key) : Brushes.Transparent;

    public string TimeText
    {
        get
        {
            var time = TimeSpan.FromSeconds(_song.DurationSec);
            return $"{(int)time.TotalMinutes}:{time.Seconds:00}";
        }
    }

    /// <summary>How much faster or slower than the song before, e.g. "+0.5"; empty when the same or not known.</summary>
    public string BpmStepText => Math.Abs(_bpmStep) < SmallestShownBpmStep
        ? ""
        : (_bpmStep > 0 ? "+" : "−") + Math.Abs(_bpmStep).ToString("F1", CultureInfo.InvariantCulture);

    public bool IsSlower => _bpmStep < 0;

    /// <summary>Bring the row to <paramref name="place"/>, the <paramref name="number"/>th song, after <paramref name="before"/>.</summary>
    public void Apply(SetSong place, int number, SetSong? before)
    {
        _song = place.Song;
        _number = number;
        _arriving = before?.ToNext;
        _bpmStep = before is not null && PlayedBpm(before.Song) > 0 && PlayedBpm(_song) > 0 ? PlayedBpm(_song) - PlayedBpm(before.Song) : 0;

        // The same two songs keep their join, open or not; other neighbours are another join.
        if (_join is not null && place.ToNext is { } next && _join.Join.ToEntryId == next.ToEntryId) _join.Join = next;
        else _join = place.ToNext is null ? null : new SetJoinViewModel(place.ToNext);
        Notify("");
    }

    public void RefreshThemeBindings() => Notify(nameof(KeyBrush));

    /// <summary>The tempo a deck plays the song at: the grid's times the DJ's half/double choice.</summary>
    private double PlayedBpm(SongProfile song) => song.Bpm * (song.BpmMultiplier > 0 ? song.BpmMultiplier : 1);

    /// <summary>An empty name means every property.</summary>
    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
