using Sholto.Data.Messaging;

namespace Sholto.Data.Tutorial;

/// <summary>The tour's saved progress (see <see cref="SaveTutorialProgress"/>). Nothing saved, or a value that
/// cannot be read, answers <see cref="TutorialStatus.NotStarted"/> with no step and no chapters done.</summary>
public readonly record struct GetTutorialProgress() : IQuery<Task<TutorialProgress>>;
