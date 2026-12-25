using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>Move one edge of the running loop to <see cref="Sec"/> (track seconds), e.g. by dragging its
/// handle on the waveform; snapped to the nearest beat when snapping is on.</summary>
public readonly record struct MoveLoopEdge(int Deck, LoopEdge Edge, double Sec, Origin Origin) : IDeckCommand;
