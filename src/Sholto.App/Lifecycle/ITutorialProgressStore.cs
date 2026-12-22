using Sholto.Data.Messaging;
using Sholto.Data.Tutorial;

namespace Sholto.App.Lifecycle;

/// <summary>The saved progress of the first-run tour: saves it (<see cref="SaveTutorialProgress"/>) and answers it
/// (<see cref="GetTutorialProgress"/>).</summary>
public interface ITutorialProgressStore
    : ICommandHandler<SaveTutorialProgress>, IQueryHandler<GetTutorialProgress, Task<TutorialProgress>>;
