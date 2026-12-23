using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.Snapshot;

namespace Sholto.Interface.Mcp.Tests.Doubles;

/// <summary>A snapshot the test fills in by hand.</summary>
public sealed class FakeAppSnapshot : IAppSnapshot
{
    private readonly DeckSnapshot[] _decks = [new(0), new(1)];

    public MixSnapshot Mix { get; } = new();

    public SetPlayChanged SetPlay { get; set; }

    public DeckSnapshot Deck(int deck) => _decks[deck];
}
