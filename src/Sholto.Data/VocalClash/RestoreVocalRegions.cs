using Sholto.Data.Messaging;

namespace Sholto.Data.VocalClash;

/// <summary>Forget the deck's hand-erased vocal bars, so its green bars show as the detector found them.</summary>
public readonly record struct RestoreVocalRegions(int Deck, Origin Origin) : IDeckCommand;
