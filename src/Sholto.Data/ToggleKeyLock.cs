namespace Sholto.Data;

/// <summary>Flip a deck's Key lock.</summary>
public readonly record struct ToggleKeyLock(int Deck, Origin Origin) : ICommand;
