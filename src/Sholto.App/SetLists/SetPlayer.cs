using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Transitions;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetPlayer"/>
/// <remarks>Not written yet: it does nothing.</remarks>
public sealed class SetPlayer(IDecks decks, IPlannedTransitions transitions, ICommandHandler<LoadTrackIntoDeck> loader, ISetListReader reader,
    ITempoSettle settle, IFrameClock clock, IEventPublisher publisher, IOptions<SetListOptions> options, ILog log) : ISetPlayer
{
    private readonly IDecks _decks = decks;
    private readonly IPlannedTransitions _transitions = transitions;
    private readonly ICommandHandler<LoadTrackIntoDeck> _loader = loader;
    private readonly ISetListReader _reader = reader;
    private readonly ITempoSettle _settle = settle;
    private readonly IFrameClock _clock = clock;
    private readonly IEventPublisher _publisher = publisher;
    private readonly SetListOptions _options = options.Value;
    private readonly ILog _log = log;

    public void Start() { }

    public void OnFrame(DateTime now) { }

    public void Handle(in StartSetList command) { }

    public void Handle(in StopSetList command) { }

    public void Handle(in SetListsChanged e) { }

    public void Handle(in TrackLoadFailed e) { }
}
