namespace Sholto.App.Decks.Readiness;

/// <summary>Whether a deck is ready for a command, by the command's policy.</summary>
public interface IDeckReadiness
{
    /// <summary>True when a command with this policy may run on the deck now. When it may not, nothing is changed and
    /// <c>DeckNotReady</c> says why (except for the platter, whose stream of messages is dropped quietly).</summary>
    bool Admit(int deck, DeckCommandPolicy policy);
}
