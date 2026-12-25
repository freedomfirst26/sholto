using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Audio.Decks;

/// <summary>
/// A deck's beatgrid correction model. madmom's detection is treated as
/// immutable; what the user sees/hears is a small (bpmOverride, offsetSec)
/// correction regenerated on top of it. See <see cref="DeckBeatgrid"/> for
/// the implementation moved out of <c>Deck</c>, and its file header comment
/// for the full model.
/// </summary>
public interface IDeckBeatgrid
{
    /// <summary>True once any nudge has been applied to the current track's
    /// grid.</summary>
    bool IsGridNudged { get; }

    event Action<bool>? GridNudgedChanged;

    /// <summary>The DJ adjusted the grid: a nudge, a fine nudge, a BPM edit, a two-point grid or a reset. Arguments
    /// are the effective grid before and after: the same anchor with another tempo means the BPM was stepped, another
    /// anchor with another tempo that the grid was laid afresh over the audio. Raised on the calling thread
    /// once the new grid is published, and only when the effective grid actually changed. Never raised by loading a track, by analysis landing, or by a saved
    /// adjustment being applied on load. A reset is raised as up to three steps, each starting where the last ended (the
    /// tempo back, the phase back, then off a two-point or imported grid), so a listener can undo each edit in kind and
    /// move saved positions with the grid safely.</summary>
    event Action<Beatgrid, Beatgrid>? GridAdjusted;

    /// <summary>Apply a saved/loaded adjustment. Safe to call before or after
    /// detection lands.</summary>
    void ApplyGridAdjustment(double? bpmOverride, double offsetSec);

    /// <summary>Width adjust: change the effective BPM by
    /// <paramref name="deltaBpm"/> and regenerate the grid spacing.</summary>
    void AdjustBpm(double deltaBpm);

    /// <summary>Coarse phase shift: move the whole grid by N beats.</summary>
    void NudgeGrid(int beats);

    /// <summary>Fine phase shift: move the whole grid by
    /// <paramref name="seconds"/> (typically ±10 ms).</summary>
    void NudgeGridFine(double seconds);

    /// <summary>Set the grid from two clicked downbeat points.</summary>
    void SetGridFromTwoPoints(double tA, double tB);

    /// <summary>Reset the grid to madmom's detection. Nothing happens (and nothing is saved) before a detection has landed.</summary>
    void ResetGrid();
}
