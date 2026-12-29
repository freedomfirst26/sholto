using Sholto.Data.Messaging;
using Sholto.Data.Mixer;

namespace Sholto.Data.Cues;

/// <summary>Rename and recolour the hot cue on a pad (0-7); its position stays. A null or blank name clears the name.
/// Nothing happens when the pad is empty.</summary>
public readonly record struct UpdateHotCue(int Deck, int Pad, CueColour Colour, string? Name, Origin Origin) : IDeckCommand;
