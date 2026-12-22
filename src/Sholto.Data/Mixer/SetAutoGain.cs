using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>Turn auto gain on or off for both decks: on, each deck is levelled to the same loudness (its measured
/// loudness against the App's target) under TRIM; off, the decks play at their mastered level and TRIM alone sets
/// it. The App remembers it for the next launch and answers with <see cref="AutoGainChanged"/>.</summary>
public readonly record struct SetAutoGain(bool On, Origin Origin) : ICommand;
