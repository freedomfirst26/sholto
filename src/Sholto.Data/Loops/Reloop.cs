using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>RELOOP. With no loop running: re-engage the deck's last loop of this track and jump to its start.
/// With a loop running: jump to its start.</summary>
public readonly record struct Reloop(int Deck, Origin Origin) : ICommand;
