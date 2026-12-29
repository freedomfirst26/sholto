using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>Save a hot cue on a pad (0-7) at the deck's playhead (beat-snapped when snapping is on), as an empty
/// pad does on the controller. Nothing happens when the pad is already set or no track is loaded.</summary>
public readonly record struct SetHotCueAtPlayhead(int Deck, int Pad, Origin Origin) : IDeckCommand;
