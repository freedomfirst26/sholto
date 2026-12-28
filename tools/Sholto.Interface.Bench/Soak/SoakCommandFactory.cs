using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.Timing;
using Sholto.App.Memory;
using Sholto.Data.Logging;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.LoadStall;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Bench.Scripts;

namespace Sholto.Interface.Bench.Soak;

/// <summary>Composes <c>soak</c> with every engine option at its default.</summary>
public sealed class SoakCommandFactory(ILogFactory logs)
{
    private readonly ILogFactory _logs = logs;

    public ISoakCommand Create(TextWriter output)
    {
        var options = Options.Create(new SoakOptions());
        var keyLock = Options.Create(new KeyLockOptions());
        var effects = new DeckEffectFactory(new TempoMath(), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()),
            Options.Create(new PadEffectOptions()));
        var providers = new PlaybackProviderFactory(Options.Create(new LoopOptions()), Options.Create(new VarispeedOptions()),
            new KeyLockStretcherFactory(keyLock), keyLock);
        // The decoder serves only streaming loads, which the soak has none of.
        var playbacks = new SoundFlowDeckPlaybackFactory(effects.DeckChain, providers, new NoOpAudioFileDecoder(), _logs);
        var routers = new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions()));
        var managed = new ManagedSoakEngineFactory(playbacks, routers, new SoundFlowDeckFormat(), new MonotonicSleeper());

        var native = new NativeSoakEngineFactory(new NativeBenchLibraryFactory().Create(), _logs);
        var engines = new Dictionary<string, Func<SoakShape, ISoakEngine>>
        {
            ["managed"] = managed.Create,
            ["native"] = native.Create,
        };
        var runner = new SoakRunner(new SoakPresser(new SoakTracks(new ScriptSignals(), options), options),
            new SoakAllocator(options), new GcMeter(), new RuntimeStopWatcher(), new GcLatencyPolicy(), options);
        return new SoakCommand(engines, runner, new SoakJudge(options), options, output);
    }
}
