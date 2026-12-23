using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Data.Logging;
using Sholto.Data.Timing;

namespace Sholto.App.Performance;

public interface IMagnetSnapFactory
{
    IMagnetSnap Create(IDecks decks, IJogRecencyReader recency, IBeatPositionReader positions, IFrameClock clock,
        IOptions<MagnetismOptions> options, ILog log, IBarPhaseError barPhase, IMagnalockSwitch magnalock);
}
