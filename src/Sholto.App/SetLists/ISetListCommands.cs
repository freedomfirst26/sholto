using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Handles the three writes to set lists. Each is answered by exactly one <see cref="SetListWriteFinished"/>.</summary>
public interface ISetListCommands : ICommandHandler<SaveSetList>, ICommandHandler<SetJoins>, ICommandHandler<DeleteSetList>;
