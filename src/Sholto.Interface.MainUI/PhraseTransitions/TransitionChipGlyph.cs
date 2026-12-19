namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>The picture the transition chip shows: one shape per stage, the words only in its tooltip.</summary>
public enum TransitionChipGlyph
{
    /// <summary>Nothing queued: the chip is hidden.</summary>
    None,

    /// <summary>Queued, more than a bar from the line: a clock face beside the bars to go.</summary>
    Clock,

    /// <summary>The last bar before the line: four beat cells, the beats left lit.</summary>
    BeatCells,

    /// <summary>Past the line, mixing: two crossing sliders.</summary>
    Mix,

    /// <summary>The queue was refused: a slashed circle.</summary>
    Refused,
}
