using Microsoft.Extensions.Options;
using Sholto.App.Lifecycle;
using Sholto.App.Mixer;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.App.Tests.Performance;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Analysis;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App.Commands;
using Sholto.App.Glance;
using Xunit;

namespace Sholto.App.Tests.Library;

/// <summary>The core builds the Track List analysis handler and the command registry routes both of its
/// commands to it.</summary>
public class TrackListAnalysisRegistrationTests
{
    [Fact]
    public void The_core_builds_the_handler_and_both_commands_are_registered()
    {
        var rig = new PerformanceRig();
        var bus = new DataBus(new ThrowingFailureSink());
        var registry = new RecordingCommandRegistry();

        new CommandHandlersFactory(new ImmediateAppThread(), bus, new NullHintCounter(), Options.Create(new GlanceOptions()), new RecordingLogFactory(),
            Options.Create(new Sholto.App.Decks.BeatJumpOptions()),
            new Sholto.App.Recording.NullMixRecording(), new Sholto.App.Audio.BeatFx.BeatFxCatalog(), Microsoft.Extensions.Options.Options.Create(new Sholto.App.BeatFx.BeatFxOptions())).Register(
            registry, bus, rig.Core, new CueRouting(rig.Core.Decks, new RecordingMasterCueOutput(), bus), new InspectMode(bus),
            rig.Platter, new NullAppLifecycle(), transition: null, setPlayer: null);

        Assert.IsType<TrackListAnalysisHandler>(rig.Core.TrackListAnalysis);
        Assert.Contains(typeof(AnalyzeTrackList), registry.Registered);
        Assert.Contains(typeof(CancelTrackListAnalysis), registry.Registered);
    }
}
