namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Which of a deck's three bands (the disc bloom's bass / mid / high glows) stand for a stem that is
/// turned down. Each band is the one whose EQ knob, with SHIFT held, rides that stem on the DDJ-FLX4:
/// LOW → drums, MID → instrumental, HI → vocals. A stem is down while muted or while its level is at or under
/// the down level (from <c>DeckViewOptions</c>).</summary>
public interface IDeckStemBands
{
    bool LowDown { get; }
    bool MidDown { get; }
    bool HighDown { get; }

    /// <summary>One line per greyed band ("Bass band: drums stem down"), or null when no band is greyed.</summary>
    string? Tip { get; }

    /// <summary>Stores whether the stem is muted; true only when its band's greyed state changed. False for a
    /// stem outside 0..2.</summary>
    bool SetMuted(int stem, bool muted);

    /// <summary>Stores the stem's level; true only when its band's greyed state changed. False for a stem
    /// outside 0..2.</summary>
    bool SetLevel(int stem, double level);
}
