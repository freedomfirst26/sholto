namespace Sholto.App.Audio.Decks;

public interface IDeckVocalEdits
{
    /// <summary>"Not vocals": removes a span of the loaded track from its green vocal bars and remembers that for the
    /// track. Nothing happens before the deck's stems have produced bars.</summary>
    void EraseVocalRegion(double startSec, double endSec);

    /// <summary>Forgets the loaded track's hand edits, so its green vocal bars show as detected.</summary>
    void RestoreVocalRegions();
}
