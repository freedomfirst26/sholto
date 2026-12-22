namespace Sholto.Data.VocalClash;

/// <summary>How the two decks' vocals relate over the coming bars. None: nothing ahead, not both playing, or either deck's vocals cannot be heard (vocal stem off or near zero, or channel silent). Unknown: a playing deck has no vocal map. Potential: no longer raised (a silenced side now means None); kept for the UI that still renders it. Ahead: audible clash in more than the "soon" window. Soon: audible clash within it. Now: both audible vocals overlap this moment.</summary>
public enum VocalClashState
{
    None,
    Unknown,
    Potential,
    Ahead,
    Soon,
    Now,
}
