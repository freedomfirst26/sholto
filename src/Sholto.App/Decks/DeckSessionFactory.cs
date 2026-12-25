using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Timing;
using Sholto.App.Decks.Previews;
using Sholto.App.Decks.Readiness;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Decks;

/// <summary>Holds the collaborators every <see cref="DeckSession"/> shares and builds one per call, over a
/// new deck from <see cref="IDeckFactory"/>.</summary>
public sealed class DeckSessionFactory(
    IDeckFactory decks,
    IPhraseSectionAnalyzer sectionAnalyzer,
    IFrameClock clock,
    IAppThread appThread,
    IEventPublisher publisher,
    ILogFactory logs,
    IAudioCallbackStamp callbackStamp) : IDeckSessionFactory
{
    private readonly IDeckFactory _decks = decks;
    private readonly ILog _deckLog = logs.Create("Deck");
    private readonly ISectionLayoutFactory _sectionLayouts = new SectionLayoutFactory(sectionAnalyzer, logs.Create("Deck"));
    private readonly IFrameClock _clock = clock;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IAudioCallbackStamp _callbackStamp = callbackStamp;

    public IDeckSession Create(int index)
    {
        var ports = _decks.Create();
        var session = new DeckSession(index, ports, new DeckGain(ports.Mixer), new DeckStemMix(index, ports.Stems, _publisher), new DeckChannel(index, ports.Effects, _publisher), new DeckTuneEditor(ports.Beatgrid, _deckLog), new DeckTempoControl(ports.Loading, ports.Tempo, _deckLog), new DeckPlayPhase(index, _clock, _publisher), new DeckAnalysisEvents(ports.Loading, _sectionLayouts, _appThread), new DeckHeldEffects(index, ports.Effects, _publisher), new DeckHolding(), new DeckPreview(), _appThread, _publisher, _deckLog, _callbackStamp);
        // The session publishes the transport phase, stem mutes, EQ, filter, trim and echo itself; this publishes the rest of
        // what an interface shows, from the first moment, so a subscriber that joins later is replayed it.
        new DeckEventPublisher(session, _publisher).Start();
        return session;
    }
}
