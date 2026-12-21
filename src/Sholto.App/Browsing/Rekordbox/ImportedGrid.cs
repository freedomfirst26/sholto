namespace Sholto.App.Browsing.Rekordbox;

/// <summary>A steady-tempo 4/4 beatgrid read from rekordbox: its tempo and the track second of a downbeat (beat 1 of
/// a bar).</summary>
public sealed record ImportedGrid(double Bpm, double DownbeatSec);
