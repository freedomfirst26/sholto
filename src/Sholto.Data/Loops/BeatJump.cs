using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>Move the playhead by <see cref="Beats"/> beats of the track's BPM (negative = back).</summary>
public readonly record struct BeatJump(int Deck, double Beats, Origin Origin) : IDeckCommand;
