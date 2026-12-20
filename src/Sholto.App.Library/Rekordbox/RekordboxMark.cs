namespace Sholto.App.Library.Rekordbox;

/// <summary>One <c>POSITION_MARK</c> of a rekordbox track. <see cref="Num"/> is the hot-cue pad (0-7) or -1 for a
/// memory cue. Positions are track seconds; <see cref="EndSec"/> is set only for a <see cref="RekordboxMarkType.Loop"/>.
/// <see cref="Name"/> is null when empty; <see cref="Colour"/> is null unless all of Red, Green and Blue are given.</summary>
public sealed record RekordboxMark(
    RekordboxMarkType Type,
    int Num,
    double StartSec,
    double? EndSec,
    string? Name,
    RekordboxRgb? Colour);
