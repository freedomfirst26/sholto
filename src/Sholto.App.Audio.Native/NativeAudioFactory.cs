using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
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
    IEngineLibraryFile library,
    ILogFactory logs) : INativeAudioFactory
{
    private readonly IOptions<GainStagingOptions> _gain = gain;
    private readonly IOptions<VarispeedOptions> _varispeed = varispeed;
    private readonly IOptions<KeyLockOptions> _keyLock = keyLock;
    private readonly IOptions<LoopOptions> _loop = loop;
    private readonly IOptions<TrimOptions> _trim = trim;
    private readonly IOptions<EffectDriveOptions> _drive = drive;
    private readonly IOptions<PadEffectOptions> _pad = pad;
    private readonly IOptions<AudioTimingOptions> _timing = timing;
    private readonly IOptions<MixRecordingOptions> _recording = recording;
    private readonly IEngineLibraryFile _library = library;
    private readonly ILogFactory _logs = logs;

    public NativeAudioSelection Create() => Create(new NativeEngineApi());

    internal NativeAudioSelection Create(INativeEngineApi api)
    {
        var log = _logs.Create("AudioEngine");
        var config = new NativeEngineConfigFactory(_gain, _varispeed, _keyLock, _loop, _trim, _drive, _pad, _timing, _recording);
        // The file first: a wrong one is never loaded.
        var refusal = _library.Refusal() ?? new NativeEngineProbe(api, config).Refusal();
        if (refusal is not null)
        {
            log.Error($"the sound engine cannot be used: {refusal}");
            return new NativeAudioSelection(null);
        }
        log.Info("sound engine loaded");
        var engineConfig = config.Create();
        var session = new NativeEngineSession(api, engineConfig, new BufferLoans(), log);
        var decks = new NativeDeckPlaybackFactory(session, new DeckEffectCatalog(), log);
        return new NativeAudioSelection(new NativeAudio(session, decks, new NativeOutputEnumerator(api, engineConfig), log));
    }
}
