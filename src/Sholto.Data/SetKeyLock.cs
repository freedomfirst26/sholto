namespace Sholto.Data;

/// <summary>Turn a deck's Key lock on or off: with it on, changing the tempo keeps the track's key.</summary>
public readonly record struct SetKeyLock(int Deck, bool On, Origin Origin) : ICommand;
