namespace Sholto.Data.Transitions;

/// <summary>Which stems a phrase transition leaves alone on one deck (true). A stem that is false leaves during the
/// transition on the outgoing deck, and arrives during it on the incoming one. Stems only: volume, EQ, filter and
/// crossfader are the DJ's and no transition touches them.</summary>
public readonly record struct TransitionDeckSettings(bool Drums, bool Vocals, bool Instrumental);
