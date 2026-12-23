using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Transitions;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetPlayerFactory"/>
public sealed class SetPlayerFactory : ISetPlayerFactory
{
    public ISetPlayer Create(IDecks decks, IPlannedTransitions transitions, ICommandHandler<LoadTrackIntoDeck> loader, ISetListReader reader,
        IFrameClock clock, IEventPublisher publisher, IOptions<SetListOptions> options, ILogFactory logs) =>
        new SetPlayer(decks, transitions, loader, reader, new TempoSettle(decks, options), clock, publisher, options, logs.Create("SetPlayer"));
}
