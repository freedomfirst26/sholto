using Sholto.Data.Messaging;

namespace Sholto.Data.Tutorial;

/// <summary>The tour moved to a new step, paused, finished or was declined: the App saves <see cref="Progress"/>
/// across launches, read back with <see cref="GetTutorialProgress"/>.</summary>
public readonly record struct SaveTutorialProgress(TutorialProgress Progress, Origin Origin) : ICommand;
