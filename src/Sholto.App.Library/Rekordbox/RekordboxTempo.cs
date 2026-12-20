namespace Sholto.App.Library.Rekordbox;

/// <summary>One <c>TEMPO</c> point of a rekordbox beatgrid: from <see cref="InizioSec"/> (track seconds) the grid
/// runs at <see cref="Bpm"/>, in time signature <see cref="Metro"/> (e.g. "4/4"), and that beat is beat
/// <see cref="Battito"/> of its bar (1-4).</summary>
public sealed record RekordboxTempo(double InizioSec, double Bpm, string Metro, int Battito);
