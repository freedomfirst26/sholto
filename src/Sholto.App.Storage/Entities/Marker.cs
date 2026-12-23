namespace Sholto.App.Storage.Entities;

/// <summary>A saved position on a track — our equivalent of a Rekordbox memory cue.
/// A track can have many. Rendered on the waveform and reachable for quick jumps;
/// In/Out markers can be chained across decks via <see cref="MarkerLink"/>.</summary>
internal sealed class Marker
{
    public int Id { get; set; }
    public Guid TrackId { get; set; }
    /// <summary>Position in track seconds.</summary>
    public double PositionSecs { get; set; }
    public MarkerKind Kind { get; set; } = MarkerKind.Memory;
    /// <summary>Hot-cue pad 0-7; set only for <see cref="MarkerKind.Hot"/>.</summary>
    public int? Slot { get; set; }
    /// <summary>The <c>CueColour</c> as an int, for any kind; null on rows saved before colours (a memory cue
    /// then reads as Red, a saved loop as Orange).</summary>
    public int? Colour { get; set; }
    /// <summary>The DJ's name for the point, any kind; null when unnamed.</summary>
    public string? Label { get; set; }
    /// <summary>End in track seconds; set only for <see cref="MarkerKind.Loop"/> (a saved loop).</summary>
    public double? EndSecs { get; set; }
    /// <summary>True on the track's one active saved loop, which engages by itself when playback reaches it.</summary>
    public bool IsActiveLoop { get; set; }
    /// <summary>For a hot cue, how its pad triggers: 0 = Play (jump and play on), 1 = Hold (plays while held). 0 on every
    /// other row and on cues saved before the setting.</summary>
    public int HotCueMode { get; set; }
    public DateTime CreatedAt { get; set; }

    public Track Track { get; set; } = null!;
}
