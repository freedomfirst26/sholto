using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App.Decks;
using Sholto.App.Performance;

namespace Sholto.App.Tests.Performance;

/// <summary>The performance buckets over a real headless core (<see cref="HeadlessCore"/>) and a manual clock, with each
/// bucket reachable by its public surface (the production factory hides the shared jog recency).</summary>
internal sealed class PerformanceRig
{
    public CoreStack Core { get; }
    public DataBus Bus { get; }
    public ManualFrameClock Clock { get; }
    public JogRecency Recency { get; }
    public JogSeek Seek { get; }
    public ScratchEngine Scratch { get; }
    public IMagnetSnap Magnet { get; }
    public Platter Platter { get; }
    public PerformanceTick Tick { get; }

    public PerformanceRig(ManualFrameClock? clock = null, bool rekordboxImport = true, bool setLists = false)
    {
        Clock = clock ?? new ManualFrameClock();
        var headless = new HeadlessCore(rekordboxImport, setLists);
        Core = headless.Core;
        Bus = headless.Bus;
        var scratchOptions = Options.Create(new ScratchOptions());
        Recency = new JogRecency(Clock, scratchOptions);
        Seek = new JogSeek(Core.Decks, Recency);
        Scratch = new ScratchEngine(Core.Decks, Core.Playback, Recency, Clock, scratchOptions, new RecordingLogFactory().Create("scratch"));
        Magnet = new MagnetSnapFactory().Create(Core.Decks, Recency, new BeatPositionReader(), Clock, Options.Create(new MagnetismOptions()), new RecordingLogFactory().Create("Magnet"), new BarPhaseError(), Core.Magnalock);
        Platter = new Platter(Core.Decks, Scratch, Seek, Recency, scratchOptions, Core.ManualLoop);
        Tick = new PerformanceTick(Clock, Core.Decks, Magnet, Seek, Scratch);
    }
}
