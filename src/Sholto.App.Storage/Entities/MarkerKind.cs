namespace Sholto.App.Storage.Entities;

/// <summary>What a marker is used for. Memory = a plain saved position (Rekordbox
/// "memory cue"); In/Out designate transition points that a <see cref="MarkerLink"/>
/// can chain across decks; Hot = a quick-jump performance cue; Cue = the track's one transport
/// CUE point; Loop = a saved loop, from <see cref="Marker.PositionSecs"/> to <see cref="Marker.EndSecs"/>
/// (stored as text, so adding a kind needs no migration).</summary>
internal enum MarkerKind
{
    Memory,
    In,
    Out,
    Hot,
    Cue,
    Loop,
}
