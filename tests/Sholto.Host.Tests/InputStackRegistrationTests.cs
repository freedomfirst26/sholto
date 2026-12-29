using Sholto.App.Analysis.Analyzers;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Lifecycle;
using Sholto.Data.Appearance;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Host.Crash;
using Sholto.Host.Stacks;
using Sholto.TestSupport.Decks;
using Sholto.TestSupport.Timing;

namespace Sholto.Host.Tests;

/// <summary>Commands sent on the composed app's own bus, handled by what its input stack registers.</summary>
[Collection(ComposedAppCollection.Name)]
public class InputStackRegistrationTests
{
    // An unhandled command is only logged, so a Command nobody registered would look like a tool that does nothing.
    [Fact]
    public void A_chosen_bpm_sent_on_the_bus_reaches_the_deck()
    {
        var app = new AppStackFactory(
            new CrashLogLocator(Path.Combine(Path.GetTempPath(), "sholto-input-logs-" + Guid.NewGuid().ToString("N")))).Create();
        var deck1 = Analysed(0);
        var deck2 = Analysed(1);
        var core = app.CoreFactory.Build(deck1.Session, deck2.Session);
        app.InputStackFactory.Build(new SilentControlSurface(), core, new SilentKeyboard(), app.Options, new SettableFrameClock(),
            new ImmediateAppThread(), app.MasterCueOutput, new NullAppLifecycle());

        app.Sender.Send(new SetTempoBpm(1, 126, new Origin(InterfaceIds.Mcp, "set_tempo", "call", 1)));

        Assert.Equal(126, deck2.Session.EffectiveBpm, 3);
        Assert.Equal(128, deck1.Session.EffectiveBpm, 3);
    }

    private static DeckSessionRig Analysed(int index)
    {
        var ports = new ScriptedPorts(new TestDeckFactory().Create());
        var rig = new DeckSessionRig(ports, index);
        rig.Session.LoadTrack(new Track("/music/made-up.mp3", "Made up", "", TimeSpan.FromMinutes(3)), "/music/made-up.mp3", []);
        ports.ScriptedLoading.Analysis.Set(new BasicAnalysis(
            new WaveformPeaks(Min: [-0.5f], Max: [0.5f], Low: [0.1f], Mid: [0.2f], High: [0.3f], SamplesPerPeak: 1024, SampleRate: 48000),
            Bpm: 128, BeatTimes: [], DownbeatTimes: []));
        return rig;
    }
}
