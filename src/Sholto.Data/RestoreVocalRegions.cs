namespace Sholto.Data;

/// <summary>Forget the deck's hand-erased vocal bars, so its green bars show as the detector found them.</summary>
public readonly record struct RestoreVocalRegions(int Deck, Origin Origin) : ICommand;
