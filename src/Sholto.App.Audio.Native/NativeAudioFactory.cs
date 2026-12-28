using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.Timing;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Native;

/// <summary>For the composition root: checks the library and, if it will do, builds what has to exist before the decks.</summary>
public sealed class NativeAudioFactory(
    IOptions<GainStagingOptions> gain,
    IOptions<VarispeedOptions> varispeed,
    IOptions<KeyLockOptions> keyLock,
    IOptions<LoopOptions> loop,
    IOptions<TrimOptions> trim,
    IOptions<EffectDriveOptions> drive,
    IOptions<PadEffectOptions> pad,
    IOptions<AudioTimingOptions> timing,
    IOptions<MixRecordingOptions> recording,
    ILogFactory logs) : INativeAudioFactory
{
    private const string Fallback =
        "The experimental sound engine could not be used, so Sholto is playing through its usual one. The log says why.";

    private readonly IOptions<GainStagingOptions> _gain = gain;
    private readonly IOptions<VarispeedOptions> _varispeed = varispeed;
    private readonly IOptions<KeyLockOptions> _keyLock = keyLock;
    private readonly IOptions<LoopOptions> _loop = loop;
    private readonly IOptions<TrimOptions> _trim = trim;
    private readonly IOptions<EffectDriveOptions> _drive = drive;
    private readonly IOptions<PadEffectOptions> _pad = pad;
    private readonly IOptions<AudioTimingOptions> _timing = timing;
    private readonly IOptions<MixRecordingOptions> _recording = recording;
    private readonly ILogFactory _logs = logs;

    public NativeAudioSelection Create() => Create(new NativeEngineApi());

    internal NativeAudioSelection Create(INativeEngineApi api)
    {
        var log = _logs.Create("AudioEngine");
        var config = new NativeEngineConfigFactory(_gain, _varispeed, _keyLock, _loop, _trim, _drive, _pad, _timing, _recording);
        var refusal = new NativeEngineProbe(api, config).Refusal();
        if (refusal is not null)
        {
            log.Warn($"native sound engine not used: {refusal}; using the C# engine");
            return new NativeAudioSelection(null, Fallback);
        }
        log.Info("using the native sound engine");
        var session = new NativeEngineSession(api, config.Create(), new BufferLoans(), log);
        var decks = new NativeDeckPlaybackFactory(session, new DeckEffectCatalog(), log);
        return new NativeAudioSelection(new NativeAudio(session, decks, log), null);
    }
}
