using Sholto.Data.SetLists;

namespace Sholto.Interface.Mcp.Snapshot;

/// <summary>The app's state as its events last told it. App thread only.</summary>
public interface IAppSnapshot
{
    /// <summary>Deck 0 or 1; never null.</summary>
    DeckSnapshot Deck(int deck);

    MixSnapshot Mix { get; }

    /// <summary>The playing set list; stage Off while none plays.</summary>
    SetPlayChanged SetPlay { get; }
}
