using Sholto.App.Performance;
using Sholto.Data.Decks;
using Sholto.Data.Library;

namespace Sholto.App.Tests.Decks;

/// <summary>A magnet snap that does nothing but let the test raise its link event.</summary>
internal sealed class F9FakeMagnetSnap : IMagnetSnap
{
    public event Action<MagnetLink>? LinkChanged;

    public void Raise(MagnetLink link) => LinkChanged?.Invoke(link);

    public bool IsLocked { get; set; }

    public double Factor() => 1.0;

    public void Update()
    {
    }

    public bool SyncTo(int deck) => false;

    public void Yield(int deck) { }

    public void Handle(in SyncDeck command) => SyncTo(command.Deck);
}
