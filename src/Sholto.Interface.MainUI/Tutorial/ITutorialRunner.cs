using Sholto.Data.Tutorial;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>What the tour menu may ask of the tour.</summary>
public interface ITutorialRunner
{
    TutorialScript Script { get; }

    TutorialProgress Progress { get; }

    /// <summary>False for a chapter that cannot be played now, so the menu leaves it out: the controller chapter, while
    /// the controller in use has no guide.</summary>
    bool IsAvailable(TutorialChapter chapter) => true;

    /// <summary>Plays the essential chapters: from the saved step when in progress, else the first essential chapter.</summary>
    void StartEssentials();

    /// <summary>Plays that chapter alone.</summary>
    void StartChapter(string chapterId);

    /// <summary>"Not now": saves Declined, so the tour is never offered by itself again.</summary>
    void Decline();
}
