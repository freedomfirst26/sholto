using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.Data.Effects;
using Sholto.Data.Logging;
using SoundFlow.Abstracts;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Metadata.Models;
using SoundFlow.Providers;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.Playback;

/// <summary>
/// One deck's sound through SoundFlow: the deck's <c>Mixer</c> with the effect chain on it, the <c>SoundPlayer</c> inside it
/// (rebuilt on each track load) and the data provider the player reads. The control code (<see cref="Deck"/> and its parts)
/// reaches it through <see cref="IDeckPlayback"/>; <see cref="AudioEngine"/> through <see cref="IEngineDeck"/>.
///
/// <para><b>Ordering is load-bearing.</b> Every sequence below — provider built before assigned to <c>_player</c>, the outgoing
/// player/provider disposed before the new one is wired in, <c>_scratchProvider</c>/<c>_stemProvider</c> nulled at the exact
/// point the old one stops being current — is copied unchanged from the deck. The audio callback reads
/// <c>_player</c>/the providers live; reordering any of this is a correctness bug, not a style choice.</para>
/// </summary>
public sealed class SoundFlowDeckPlayback(
    IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> effectFactories,
    IPlaybackProviderFactory providers,
    IAudioFileDecoder decoder,
    ILog log) : IStreamingDeckPlayback, IEngineDeck
{
    private readonly IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> _effectFactories = effectFactories;
    private readonly IPlaybackProviderFactory _providers = providers;
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly ILog _log = log;

    private SfEngine? _engine;
    private AudioFormat _format;
    private Mixer? _deckMixer;
    private SoundPlayer? _player;
    // Strong reference to the SoundPlayer's current data provider so we can
    // Dispose() it explicitly when ejecting a track. SoundFlow's SoundPlayer
    // does not auto-dispose its provider, so without this the previous track's
    // float[] samples (RawDataProvider) or 4×float[] stems (StemMixDataProvider)
    // would survive until the next GC sweep, potentially holding hundreds of MB.
    private SoundFlow.Interfaces.ISoundDataProvider? _currentDataProvider;
    // The provider the player reads for the whole track; the stem switch hands over through it (see HandoverFeed).
    private HandoverFeed? _handover;
    // This deck's reference to the loaded track's samples and to the stems it plays; released (and so handed back to the
    // pool) when the track comes off the deck.
    private AudioSamples? _track;
    private readonly List<StemSamples> _heldStems = [];

    // Stem playback: when stems are available we swap the SoundPlayer's data provider
    // to a StemMixDataProvider that owns the 4 decoded stem buffers and mixes them
    // on demand. The audio path stays single-player; per-stem mute is just a
    // lock-free gain write inside that provider. No extra SoundPlayers, no extra
    // mixer summing, no extra resamplers.
    private StemMixDataProvider? _stemProvider;
    // In-memory scratch-capable provider for the load path — set in LoadTrack,
    // replaced by _stemProvider once stems land (SwitchToStems retires it
    // like any other previous-track provider). See ScratchDataProvider
    // for why this exists instead of SoundFlow's own RawDataProvider.
    private ScratchDataProvider? _scratchProvider;

    // The effect chain, built once in AttachModifiers, on the control thread; read only by
    // control threads — never touched from Process.
    private Dictionary<string, DeckEffect> _effectsById = new();
    private IReadOnlyList<IDeckEffectInfo> _effectsList = [];
    private EchoEffect? _echo;
    private TransEffect? _trans;
    // Every tempo-synced effect other than the pad echo. SetEffectTempo loops over this plain array with no further
    // type checks, LINQ, or allocation.
    private ITempoSyncedEffect[] _tempoTargets = [];
    // Every DeckEffect in the attached chain, built once for ResetEffect.
    private DeckEffect[] _resettable = [];

    // Master-path gain (channel × crossfade), read lock-free by CueOutputRouter.
    private float _masterGain = 1.0f;
    // PFL cue selection; read by the audio thread.
    private volatile bool _cueActive;
    // Largest post-fader peak since the last take: the audio thread raises it, a control thread takes and clears it.
    private float _postFaderPeak;
    // The tempo fader's speed, read by the beat-gate on the audio thread.
    private float _tempoSpeed = 1.0f;

    public event Action? EffectsAttached;

    // Nothing listens for the end of a track: the app sees it from the position.
    public event Action? EndOfTrack { add { } remove { } }

    public bool IsReady => _engine is not null && _deckMixer is not null;
    public bool IsLoaded => _player is not null;
    public bool IsPlaying => _player?.State == PlaybackState.Playing;
    public bool HasStems => _stemProvider is not null;
    public bool CanScratch => Varispeed is not null;
    public long PositionSamples => _player is null ? 0 : _player.DataProvider.Position;
    public long LengthSamples => _player is null ? 0 : _player.DataProvider.Length;
    public double DurationSeconds => _player is null ? 0.0 : _player.Duration;
    public IReadOnlyList<IDeckEffectInfo> Effects => _effectsList;

    /// <summary>The stem-mix provider on the deck, or null. For tests.</summary>
    internal StemMixDataProvider? StemProvider => _stemProvider;

    /// <summary>Whichever varispeed-capable provider currently backs the SoundPlayer, or null on the streaming
    /// (ChunkedDataProvider) path where neither exists. The tempo fader and the platter scratch both drive it; they are
    /// mutually exclusive in time (the deck arbitrates).</summary>
    private IVarispeedProvider? Varispeed => (IVarispeedProvider?)_stemProvider ?? _scratchProvider;

    // — SoundFlow side (IEngineDeck / IMixSource) —

    SoundComponent IMixSource.Component =>
        _deckMixer ?? throw new InvalidOperationException("AttachEngine must be called first.");

    bool IMixSource.CueActive => _cueActive;

    float IMixSource.MasterGain => Volatile.Read(ref _masterGain);

    /// <summary>Audio thread, no allocation: raise the held peak to <paramref name="peak"/> if it is larger.</summary>
    void IMixSource.ReportPostFaderPeak(float peak)
    {
        float seen = Volatile.Read(ref _postFaderPeak);
        while (peak > seen)
        {
            float was = Interlocked.CompareExchange(ref _postFaderPeak, peak, seen);
            if (was == seen) return;
            seen = was;
        }
    }

    /// <summary>Build the deck's own mixer and the ordered post-mix effect chain on top of it. Must be called once before a
    /// track is loaded.</summary>
    void IEngineDeck.AttachEngine(SfEngine engine, AudioFormat format)
    {
        _engine = engine;
        _format = format;
        _deckMixer = new Mixer(engine, format);
        // Unity, not SoundFlow's -3 dB centre pan: the router applies the one deliberate headroom gain.
        _deckMixer.UseUnityGain();

        // Build the post-mix chain from the ordered factory list handed in
        // at construction (see DeckEffectFactory) and add each modifier to
        // the deck's own mixer IN ORDER — SoundFlow's SoundComponent.Process
        // iterates its modifier array in add order, so this is what makes
        // EQ → filter → echo (today's order, and audibly not a free choice —
        // see the stage-1 design note) the order that runs. A single EQ/
        // filter/echo instance each processes the deck's already-summed
        // signal; one stateful modifier per stem would let the 4 streams
        // trample each other's filter state.
        var effects = new SoundModifier[_effectFactories.Count];
        for (int i = 0; i < _effectFactories.Count; i++)
        {
            var modifier = _effectFactories[i](engine, format);
            _deckMixer.AddModifier(modifier);
            effects[i] = modifier;
        }

        AttachModifiers(effects);
    }

    /// <summary>Take the built chain into use: everything that is a <see cref="DeckEffect"/> is addressable by its id.
    /// Internal so tests can hand in a chain with no engine.</summary>
    internal void AttachModifiers(IReadOnlyList<SoundModifier> effects)
    {
        _echo = effects.OfType<EchoEffect>().FirstOrDefault();

        _effectsById = effects.OfType<DeckEffect>().ToDictionary(e => e.EffectId);
        _effectsList = _effectsById.Values.Cast<IDeckEffectInfo>().ToList();
        _resettable = effects.OfType<DeckEffect>().ToArray();

        // Everything in the dictionary above that also tracks tempo, except
        // the echo (SetEffectTempo handles it apart because it alone needs the
        // "only while engaged" gate).
        _tempoTargets = _effectsById.Values.OfType<ITempoSyncedEffect>().Where(e => !ReferenceEquals(e, _echo)).ToArray();

        _trans = effects.OfType<TransEffect>().FirstOrDefault();
        _trans?.AttachClock(() => PositionSamples / 2, () => Volatile.Read(ref _tempoSpeed));

        EffectsAttached?.Invoke();
    }

    // — Loading —

    public void LoadTrack(AudioSamples audio)
    {
        if (_engine is null || _deckMixer is null)
        {
            audio.Samples.Release();
            throw new InvalidOperationException("AttachEngine must be called first.");
        }

        Unload();
        _track = audio;

        // ScratchDataProvider, not SoundFlow's own RawDataProvider — its
        // varispeed support (signed speed, so the top platter can scratch a
        // track before stems land) is why it exists; see its class doc.
        var provider = _providers.CreateScratch(audio);
        _scratchProvider = provider;
        _handover = new HandoverFeed(provider);
        _currentDataProvider = _handover;
        _player = new SoundPlayer(_engine, _format, _handover);
        _player.UseUnityGain(); // exactly unity (no -3 dB pan stage) — master gain applied downstream by the router (pre-fader cue tap)

        // EQ lives on _deckMixer (post-mix) — see AttachEngine. Don't attach here.
        _deckMixer.AddComponent(_player);
        // Speed is owned by the provider (the caller's SetSpeed), never by
        // SoundFlow.SoundPlayer.PlaybackSpeed (WSOLA, chops the UI).
        _log.Info($"loaded {audio.Samples.Length} samples @ {audio.SampleRate}Hz; engine={_format.SampleRate}Hz {_format.Channels}ch {_format.Format}");
    }

    public long LoadStreaming(string filePath)
    {
        if (_engine is null || _deckMixer is null)
            throw new InvalidOperationException("AttachEngine must be called first.");

        Unload();

        // ChunkedDataProvider owns the FileStream and disposes it as part of its
        // own Dispose. We pass minimal ReadOptions — no tag/album-art parsing
        // (track metadata already lives in the library scan).
        var fileStream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var provider = new ChunkedDataProvider(_engine, fileStream,
            new ReadOptions { ReadTags = false, ReadAlbumArt = false },
            chunkSize: 32768);

        long sampleCount;
        SoundFlow.Interfaces.ISoundDataProvider playable = provider;
        if (provider.SampleRate != _format.SampleRate)
        {
            // SoundPlayer does not resample: a 44.1 kHz stream on a 48 kHz engine
            // plays 48000/44100 (8.8%) fast. Hand the file to the injected decoder
            // instead — the same resampling decode the in-memory Load path uses —
            // and play the resampled buffer. Costs the full-file decode up front.
            provider.Dispose();
            var samples = _decoder.Decode(filePath);
            var resampled = _providers.CreateScratch(samples, AudioFileDecoder.TargetSampleRate);
            _scratchProvider = resampled;
            playable = resampled;
            _currentDataProvider = resampled;
            sampleCount = samples.Length / 2;
        }
        else
        {
            _currentDataProvider = provider;
            sampleCount = provider.Length > 0 ? provider.Length / 2 : 0;
        }

        _handover = new HandoverFeed(playable);
        _currentDataProvider = _handover;
        _player = new SoundPlayer(_engine, _format, _handover);
        _deckMixer.AddComponent(_player);
        _player.UseUnityGain(); // exactly unity (no -3 dB pan stage) — master gain applied downstream by the router (pre-fader cue tap)

        _log.Info($"streaming {Path.GetFileName(filePath)} @ {provider.SampleRate}Hz; engine={_format.SampleRate}Hz; length={provider.Length} samples");
        return sampleCount;
    }

    public IPreparedStems PrepareStems(StemSamples stems) =>
        _providers.CreateStems(stems, sampleRate: AudioFileDecoder.TargetSampleRate);

    /// <summary>Hands the deck's player over to <paramref name="prepared"/> (built off the app thread over
    /// <paramref name="stems"/>) as one reference swap the audio thread makes at its next read, at the exact sample the
    /// old provider had reached: no player is removed or added, nothing is seeked and nothing big is allocated here. The deck
    /// takes ownership of both and releases the stems when the track comes off.</summary>
    public void SwitchToStems(IPreparedStems prepared, StemSamples stems)
    {
        var provider = (StemMixDataProvider)prepared;
        if (_engine is null || _deckMixer is null)
        {
            provider.Dispose();
            stems.Release();
            return;
        }

        _heldStems.Add(stems);
        _stemProvider = provider;
        // Varispeed now picks the stem provider; the outgoing scratch provider is retired by the handover.
        _scratchProvider = null;

        if (_handover is not null && _player is not null)
        {
            _handover.HandOverTo(provider, now: !IsPlaying);
            _log.Info("switched to stem-mix playback (handover)");
            return;
        }

        // Nothing was loaded through this deck's player yet: play the stems on a fresh one.
        _handover = new HandoverFeed(provider);
        _currentDataProvider = _handover;
        _player = new SoundPlayer(_engine, _format, _handover);
        _deckMixer.AddComponent(_player);
        _player.UseUnityGain(); // exactly unity (no -3 dB pan stage) — master gain applied downstream by the router (pre-fader cue tap)
        _log.Info("switched to stem-mix playback (single player)");
    }

    /// <summary>Tear down whichever player(s) are currently in the deck mixer
    /// and aggressively release the previous track's heavy memory. For a 4-min
    /// stereo track at 48 kHz this is ~92 MB in the mixed-buffer mode, and up
    /// to ~370 MB in stem mode (4 × stems). Without explicit disposal here,
    /// the float[] backing each data provider survives until the next GC sweep,
    /// which on a long DJ set produces noticeable RAM creep across track changes.</summary>
    public void Unload()
    {
        if (_player is not null)
        {
            _player.Stop();
            _deckMixer?.RemoveComponent(_player);
            _player.Dispose();
            _player = null;
        }
        // Dispose the data provider before nulling so the provider's own
        // cleanup (e.g. StemMixDataProvider null-outs the 4 stem buffers) runs.
        if (_currentDataProvider is not null)
        {
            try { _currentDataProvider.Dispose(); } catch { /* best-effort */ }
            _currentDataProvider = null;
        }
        _handover = null;
        _stemProvider = null;
        _scratchProvider = null;
        // The track and its stems come off the deck: hand their buffers back for the next load. The player is out of the
        // mixer already, and the next decode that could reuse them is hundreds of milliseconds away.
        _track?.Samples.Release();
        _track = null;
        foreach (var stems in _heldStems) stems.Release();
        _heldStems.Clear();
        // Per-stem mute state lives inside StemMixDataProvider; reset by virtue
        // of dropping the reference. A fresh load builds a fresh provider with
        // all gains at 1.0.
    }

    public void Dispose() => Unload();

    // — Transport and controls —

    public void Play() => _player?.Play();

    public void Pause() => _player?.Pause();

    public void Seek(TimeSpan position) => _player?.Seek(position);

    public void SetSpeed(float speed) => Varispeed?.SetSpeed(speed);

    public void SetKeyLock(bool on) => Varispeed?.SetKeyLock(on);

    public void SetLoop(LoopRegion? loop)
    {
        if (_stemProvider is not { } stems) return;
        // Build the wrap-crossfade tail BEFORE publishing the loop region, so
        // the audio thread can't see a loop active without a tail to fade
        // with. (SetLoop publishes the region as one immutable snapshot, and
        // BuildLoopTail's Volatile.Write completes before that publish.)
        if (loop is { } region) stems.BuildLoopTail(region.EndSample);
        stems.SetLoop(loop);
    }

    public void SetStemGain(int stem, float gain) => _stemProvider?.SetGain(stem, gain);

    public void SetMasterGain(float gain) => Volatile.Write(ref _masterGain, gain);

    public void SetCue(bool on) => _cueActive = on;

    public float TakePostFaderPeak() => Interlocked.Exchange(ref _postFaderPeak, 0f);

    // — Effects —

    public void SetEffectParam(string effectId, int paramId, double value)
    {
        // Silently a no-op before the chain is attached, and for an unknown effect id.
        if (_effectsById.TryGetValue(effectId, out var effect))
            effect.SetParam(paramId, value);
    }

    public void SetEffectTempo(double bpm, bool includeEcho)
    {
        if (includeEcho) _echo?.SetTempo(bpm);

        var targets = _tempoTargets;
        for (int i = 0; i < targets.Length; i++) targets[i].SetTempo(bpm);
    }

    public void SetTempoSpeed(float speed) => Volatile.Write(ref _tempoSpeed, speed);

    public void SetGrid(double? anchorSec, double beatPeriodSec) => _trans?.SetGrid(anchorSec, beatPeriodSec);

    public void ResetEffect(string? effectId)
    {
        if (effectId is not null)
        {
            if (_effectsById.TryGetValue(effectId, out var effect)) effect.RequestReset();
            return;
        }
        var effects = _resettable;
        for (int i = 0; i < effects.Length; i++) effects[i].RequestReset();
    }
}
