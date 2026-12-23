using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Data.Logging;
using Sholto.Data.Timing;

namespace Sholto.App.Performance;

public sealed class MagnetSnapFactory : IMagnetSnapFactory
{
    public IMagnetSnap Create(IDecks decks, IJogRecencyReader recency, IBeatPositionReader positions, IFrameClock clock,
        IOptions<MagnetismOptions> options, ILog log, IBarPhaseError barPhase, IMagnalockSwitch magnalock)
    {
        var pairs = new BeatPairReader(positions);
        var tempoTouches = new TempoTouches(decks, options.Value.TempoMatchTolerance);
        var magnetLock = new MagnetLock(decks, recency, pairs, clock, options, log, barPhase, tempoTouches);
        return new MagnetSnap(decks, recency, pairs, clock, options, log, barPhase, tempoTouches, magnetLock, magnalock);
    }
}
