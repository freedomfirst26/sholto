namespace Sholto.Data.Transitions;

/// <summary>Why a phrase transition could not be queued; <see cref="None"/> when it was not refused.</summary>
public enum TransitionRefusal
{
    None,

    /// <summary>One of the two decks has no track.</summary>
    NotLoaded,

    /// <summary>A deck has no beat grid yet.</summary>
    NoAnalysis,

    /// <summary>The outgoing deck is paused, so there is no line to go on.</summary>
    OtherNotPlaying,

    /// <summary>The incoming deck already plays.</summary>
    AlreadyPlaying,

    /// <summary>The outgoing deck has no phrase line left ahead of it.</summary>
    NoPhrases,

    /// <summary>The two tempos are too far apart to match.</summary>
    TempoOutOfReach,

    /// <summary>The outgoing deck is already past the bar the join was planned on.</summary>
    LinePassed,
}
