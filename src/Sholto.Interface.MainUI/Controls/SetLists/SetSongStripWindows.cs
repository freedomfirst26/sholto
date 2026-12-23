using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.Minimap;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>Where a song's two joins fall on its strip, in the strip's own units: the window it comes in on, the window
/// it goes out on, and the part between that is played. A side with no planned join is played to the song's edge.</summary>
public readonly record struct SetSongStripWindows
{
    public SetSongStripWindows(SongProfile song, SetJoin? arriving, SetJoin? leaving, double width, IMinimapGeometry geometry)
    {
        In = Window(song, arriving, arriving?.ToBar ?? 0, width, geometry);
        Out = Window(song, leaving, leaving?.FromBar ?? 0, width, geometry);
        PlayedFrom = In?.Left ?? 0;
        PlayedTo = Math.Max(PlayedFrom, Out?.Right ?? width);
    }

    public MinimapSpan? In { get; }
    public MinimapSpan? Out { get; }
    public double PlayedFrom { get; }
    public double PlayedTo { get; }

    private MinimapSpan? Window(SongProfile song, SetJoin? join, int bar, double width, IMinimapGeometry geometry) =>
        join is not { LengthBars: > 0 } ? null : geometry.Region(
            song.FirstDownbeatSec + bar * song.BarPeriodSec, song.FirstDownbeatSec + (bar + join.LengthBars) * song.BarPeriodSec,
            song.DurationSec, width);
}
