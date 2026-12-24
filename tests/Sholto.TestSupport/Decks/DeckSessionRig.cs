using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Audio.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App.Decks;
using Sholto.TestSupport.Diagnostics;
using Sholto.TestSupport.Timing;

namespace Sholto.TestSupport.Decks;

/// <summary>A deck session over the given ports, on a settable clock, an immediate app thread and a real
/// bus, built through the production <see cref="DeckSessionFactory"/>.</summary>
internal sealed class DeckSessionRig
{
    /// <param name="bus">The bus the session publishes on, to put both decks on one; null makes its own.</param>
    public DeckSessionRig(IDeckPorts ports, int index = 0, DataBus? bus = null)
    {
        Bus = bus ?? new DataBus(new ThrowingFailureSink());
        Ports = ports;
        Session = new DeckSessionFactory(
            new FixedDeckFactory(ports), new PhraseSectionAnalyzer(new BarFeatureExtractor(new PhraseSectionOptions()), new PhraseSectionLabeler(new PhraseSectionOptions()), new PhraseSectionOptions()), Clock, new ImmediateAppThread(), Bus, new RecordingLogFactory(), new NullAudioCallbackStamp()).Create(index);
    }

    public IDeckPorts Ports { get; }

    public SettableFrameClock Clock { get; } = new();

    public DataBus Bus { get; }

    public IDeckSession Session { get; }
}
