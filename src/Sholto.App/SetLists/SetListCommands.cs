using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListCommands"/>
/// <remarks>Not written yet: every write is answered <see cref="SetListWriteResult.NotReady"/>.</remarks>
public sealed class SetListCommands(ISetListStoreHolder stores, ISetListEditor editor, ISongProfileReader songs, ISetListReader reader,
    IAppThread appThread, IEventPublisher publisher, TimeProvider time, ILog log) : ISetListCommands
{
    private readonly ISetListStoreHolder _stores = stores;
    private readonly ISetListEditor _editor = editor;
    private readonly ISongProfileReader _songs = songs;
    private readonly ISetListReader _reader = reader;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly TimeProvider _time = time;
    private readonly ILog _log = log;

    public void Handle(in SaveSetList command) => AnswerNotReady(command.RequestId);

    public void Handle(in SetJoins command) => AnswerNotReady(command.RequestId);

    public void Handle(in DeleteSetList command) => AnswerNotReady(command.RequestId);

    private void AnswerNotReady(Guid requestId) =>
        _publisher.Publish(new SetListWriteFinished(requestId, SetListWriteResult.NotReady, "set lists are not ready", null));
}
