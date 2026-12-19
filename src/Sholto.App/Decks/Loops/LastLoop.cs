namespace Sholto.App.Decks.Loops;

/// <summary>The last loop a deck ran on its track, in track seconds, and its length in beats when known: what
/// RELOOP re-engages.</summary>
internal readonly record struct LastLoop(double StartSec, double EndSec, double? Beats);
