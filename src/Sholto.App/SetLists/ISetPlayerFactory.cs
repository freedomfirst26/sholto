using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Transitions;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <summary>Builds the <see cref="ISetPlayer"/> over the decks and the planned joins the phrase transition reads.</summary>
public interface ISetPlayerFactory
{
    ISetPlayer Create(IDecks decks, IPlannedJoins joins, ICommandHandler<LoadTrackIntoDeck> loader, ISetListReader reader,
        IFrameClock clock, IEventPublisher publisher, IOptions<SetListOptions> options, ILogFactory logs);
}
