using Sholto.App.Performance;
using Sholto.Data.Decks;
using Sholto.Data.Library;

namespace Sholto.App.Audio.Tests;

/// <summary>Magnalock out of the picture: never eligible, never snaps, never holds a lock.</summary>
internal sealed class NoMagnet : IMagnetSnap
{
    public event Action<MagnetLink> LinkChanged { add { } remove { } }

    public double Factor() => 0;

    public bool IsLocked => false;

    public void Update() { }

    public bool SyncTo(int deck) => false;

    public void Yield(int deck) { }

    public void Handle(in SyncDeck command) => SyncTo(command.Deck);
}
