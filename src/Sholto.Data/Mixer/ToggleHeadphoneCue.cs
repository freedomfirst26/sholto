using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>Flip a deck's headphone cue.</summary>
public readonly record struct ToggleHeadphoneCue(int Deck, Origin Origin) : IDeckCommand;
