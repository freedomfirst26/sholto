using Sholto.Data.Cues;
using Sholto.Interface.Mcp.Snapshot;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Finds a deck's saved hot cue by pad.</summary>
public static class HotCueLookupExtensions
{
    /// <summary>The cue on <paramref name="pad"/> (0-7), or null when the pad is empty.</summary>
    public static HotCue? HotCueOn(this DeckSnapshot deck, int pad)
    {
        foreach (var cue in deck.HotCues)
            if (cue.Pad == pad) return cue;
        return null;
    }
}
