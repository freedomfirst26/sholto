using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.App.SetLists;

/// <summary>How many bars a planned join lasts, worked out from the two songs' profiles as the phrase transition works it out
/// from two decks.</summary>
public interface IJoinLengths
{
    /// <summary>The bars from IN to OUT: the length itself, or with <see cref="TransitionLength.Auto"/> the one that fits.</summary>
    int Bars(TransitionLength length, SongProfile from, int fromBar, SongProfile to, int toBar);
}
