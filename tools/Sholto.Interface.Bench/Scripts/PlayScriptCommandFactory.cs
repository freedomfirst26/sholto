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
using Sholto.Data.Logging;
using Sholto.Interface.Bench.Rendering;

namespace Sholto.Interface.Bench.Scripts;

/// <summary>Composes <c>play-script</c> over the C# engine with every option at its default, as the script format asks:
/// the same effect chain, providers and gain staging the app builds.</summary>
public sealed class PlayScriptCommandFactory(ILogFactory logs)
{
    private readonly ILogFactory _logs = logs;

    public IPlayScriptCommand Create(TextWriter output)
    {
        var keyLock = Options.Create(new KeyLockOptions());
        var effects = new DeckEffectFactory(new TempoMath(), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()),
            Options.Create(new PadEffectOptions()));
        var providers = new PlaybackProviderFactory(Options.Create(new LoopOptions()), Options.Create(new VarispeedOptions()),
            new KeyLockStretcherFactory(keyLock), keyLock);
        // The decoder serves only streaming loads, which scripts have none of.
        var playbacks = new SoundFlowDeckPlaybackFactory(effects.DeckChain, providers, new NoOpAudioFileDecoder(), _logs);
        var routers = new CueOutputRouterFactory(Options.Create(new AudioTimingOptions { Enabled = false }),
            Options.Create(new GainStagingOptions()));
        var rigs = new ManagedScriptRigFactory(playbacks, routers, new SoundFlowDeckFormat());
        return new PlayScriptCommand(new ScriptReader(), new ScriptPlayer(rigs, new ScriptSignals(), new ScriptWavReader(), new SeekTimeFinder()), output);
    }
}
