using Sholto.App.Audio.Decks;

namespace Sholto.App.Audio.Loading;

/// <summary>What a begun load cleared about the track still in the player: enough to give the deck back to it.</summary>
internal sealed record ReplacedTrack(AnalysisSnapshot Analysis, BeatgridSnapshot Grid);
