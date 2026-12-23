using Sholto.App.Library.Markers;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Decks;

/// <summary>The eight hot-cue pads of each deck: set, jump (with a held preview while paused) and delete, kept in
/// step with what is saved for the deck's track. Publishes <c>DeckHotCuesChanged</c>. Needs the database; until
/// <see cref="Attach"/> it does nothing.</summary>
public interface IDeckHotCues
{
    /// <summary>The database is up: from now on a track that finishes loading gets its saved hot cues.</summary>
    void Attach(IHotCueStore store);

    /// <summary>A hot-cue pad (0-7) went down or up. Down on an empty pad saves a cue at the playhead; down on a
    /// saved pad jumps to it and plays on (Play mode, the default), or, in Hold mode when paused, plays while held and pauses back on the cue at release (unless
    /// <see cref="LatchPreview"/> took the preview over first). Nothing happens with no track loaded.</summary>
    void Press(int deck, int pad, bool pressed);

    /// <summary>PLAY was pressed on the deck. While a hot-cue preview is in progress (a pad held on a deck that was
    /// paused) this ends the preview without stopping it: the deck keeps playing, and the pad's release no longer
    /// pauses or seeks back to the cue. Returns true when it did, so PLAY does nothing else; false when the deck had
    /// no preview in progress, so PLAY behaves as usual.</summary>
    bool LatchPreview(int deck);

    /// <summary>Save a cue on an empty pad at the playhead (snapped when snapping is on), as an empty pad press
    /// does. Nothing happens when the pad is set, no track is loaded or the cues were not read yet.</summary>
    void SetAtPlayhead(int deck, int pad);

    /// <summary>Rename and recolour the cue on a pad, keeping its position; a blank name clears it. Nothing
    /// happens when the pad is empty.</summary>
    void Update(int deck, int pad, CueColour colour, string? name);

    /// <summary>Set how the cue on a pad triggers (play on, or play while held), keeping everything else; saved with the cue.
    /// Nothing happens when the pad is empty.</summary>
    void SetMode(int deck, int pad, HotCueTriggerMode mode);

    /// <summary>Delete the cue on a pad; nothing happens when it is empty.</summary>
    void Delete(int deck, int pad);

    /// <summary>Re-read the deck's hot cues from the store and publish them (after the grid moved them).</summary>
    Task ReloadAsync(int deck);
}
