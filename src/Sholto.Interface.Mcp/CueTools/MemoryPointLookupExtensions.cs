using Sholto.Data.Cues;
using Sholto.Interface.Mcp.Snapshot;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Finds a deck's memory cues and saved loops, and names them in answers.</summary>
public static class MemoryPointLookupExtensions
{
    /// <summary>The memory cue or saved loop with this id, or null.</summary>
    public static MemoryPoint? MemoryPointWith(this DeckSnapshot deck, int id)
    {
        foreach (var point in deck.MemoryPoints)
            if (point.Id == id) return point;
        return null;
    }

    /// <summary>Why no point with this id can be used on the deck, for an error answer.</summary>
    public static string NoMemoryPointWith(this DeckSnapshot deck, int id) => deck.IsLoaded
        ? $"deck {deck.Index + 1} has no memory cue or saved loop with id {id}; get_state lists them"
        : $"deck {deck.Index + 1} has no track loaded";

    /// <summary>"memory cue" or "saved loop".</summary>
    public static string KindName(this MemoryPoint point) => point.IsLoop ? "saved loop" : "memory cue";
}
