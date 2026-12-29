namespace Sholto.Data.Messaging;

/// <summary>A command that acts on one deck. Every such command has a policy for a deck that is not ready (still loading, or
/// empty), chosen in the App; a command without one cannot be registered.</summary>
public interface IDeckCommand : ICommand
{
    /// <summary>The deck it acts on (0 or 1), or <see cref="Origin.NoDeck"/> when the App is to choose.</summary>
    int Deck { get; }
}
