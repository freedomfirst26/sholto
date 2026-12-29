using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>Set how the hot cue on a pad (0-7) triggers: play on, or play while held. Nothing happens when the pad is empty.</summary>
public readonly record struct SetHotCueMode(int Deck, int Pad, HotCueTriggerMode Mode, Origin Origin) : IDeckCommand;
