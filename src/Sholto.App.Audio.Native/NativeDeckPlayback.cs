using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Playback;
using Sholto.Data.Effects;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Native;

/// <summary>
/// One deck of the native engine. It keeps what the deck code asked for and answers from that until the engine's
/// <c>applied_seq</c> for the deck reaches the order's number; after that the position and the play state are the
/// engine's own. Every setting is kept too, so that a new engine can be told all of it again.
///
/// <para>Buffers: the deck holds the caller's reference to the track and stems until they come off the deck. What the
/// engine reads is lent through <see cref="BufferLoans"/>, which takes references of its own, so giving the deck's
/// references back never hands an array the engine still reads to the pool.</para>
/// </summary>
internal sealed class NativeDeckPlayback : IDeckPlayback, INativeSessionMember
{
    private const int StemCount = 4;
    private const int MixParam = 100;
    private const double DefaultBpm = 128;

    private readonly NativeEngineSession _session;
    private readonly int _deck;
    private readonly IDeckEffectCatalog _catalog;
    private readonly SoundFlowSeekRounding _rounding;
    private readonly EchoTempoHold _echoHold;
    private readonly ILog _log;
    private readonly List<IDeckEffectInfo> _effectList;
    private readonly int _echo;
    private IReadOnlyList<IDeckEffectInfo> _effects = [];

    // What is on the deck.
    private AudioSamples? _track;
    private readonly List<StemSamples> _heldStems = [];
    private bool _loaded;
    private bool _hasStems;
    private long _length;

    // Orders the engine may not have applied yet.
    private ulong _loadSeq;
    private ulong _playSeq;
    private ulong _seekSeq;
    private bool _playing;
    private long _seekSample;

    // Settings.
    private float _speed = 1f;
    private bool _keyLock;
    private LoopRegion? _loop;
    private readonly float[] _stemGains = [1f, 1f, 1f, 1f];
    private float _masterGain = 1f;
    private bool _cue;
    private readonly Dictionary<(int Effect, int Param), double> _params = [];
    private double? _tempo;
    private double _sentBpm = DefaultBpm;
    private double _echoBpm = DefaultBpm;
    private double _echoBeats;
    private double _sentEchoBeats;
    private (bool Has, double Anchor, double Period)? _grid;
    private float _tempoSpeed = 1f;

    // Taken before the engine is replaced.
    private long _capturedPosition;
    private bool _capturedPlaying;

    public NativeDeckPlayback(NativeEngineSession session, int deck, IDeckEffectCatalog catalog,
        SoundFlowSeekRounding rounding, EchoTempoHold echoHold, ILog log)
    {
        _session = session;
        _deck = deck;
        _catalog = catalog;
        _rounding = rounding;
        _echoHold = echoHold;
        _log = log;
        _effectList = [.. catalog.Entries.Select(e => new NativeDeckEffectInfo(e))];
        _echo = IndexOf(DeckEffectIds.Echo);
        _echoBeats = _sentEchoBeats = Row(_echo, BeatSyncedEffect.BeatsParamId)?.Default ?? 0.5;
    }

    public event Action? EffectsAttached;

    public event Action? EndOfTrack;

    public bool IsReady
    {
        get
        {
            lock (_session.Gate) return _session.Handle != 0;
        }
    }

    public bool IsLoaded => _loaded;

    public bool IsPlaying
    {
        get
        {
            lock (_session.Gate) return PlayingNow();
        }
    }

    public bool HasStems => _hasStems;

    public bool CanScratch => _loaded;

    public long PositionSamples
    {
        get
        {
            lock (_session.Gate) return PositionNow();
        }
    }

    public long LengthSamples => _loaded ? _length : 0;

    public double DurationSeconds => _loaded ? _rounding.Duration(_length, _session.SampleRate) : 0.0;

    public IReadOnlyList<IDeckEffectInfo> Effects => _effects;

    /// <summary>The tempo fader's speed. The C interface has no call for it (see the class that sends the others).</summary>
    internal float TempoSpeed => _tempoSpeed;

    internal void RaiseEndOfTrack() => EndOfTrack?.Invoke();

    /// <summary>The engine exists: the effect chain can be named. Not under the gate, as the handler calls back.</summary>
    internal void AnnounceEffects()
    {
        if (_effects.Count > 0) return;
        _effects = _effectList;
        EffectsAttached?.Invoke();
    }

    // Loading

    public void LoadTrack(AudioSamples track)
    {
        lock (_session.Gate)
        {
            if (_session.Handle == 0)
            {
                track.Samples.Release();
                throw new InvalidOperationException("AttachEngine must be called first.");
            }

            Unload();
            // Kept even if the engine refuses the load: the caller goes on to retain this buffer for analysis, so the
            // reference must not be given back before the track comes off the deck.
            _track = track;
            ForgetPlayer();
            _length = track.Samples.Length;
            _loaded = SendTrack(track);
        }
    }

    public IPreparedStems PrepareStems(StemSamples stems) => new NativePreparedStems();

    public void SwitchToStems(IPreparedStems prepared, StemSamples stems)
    {
        var mix = (NativePreparedStems)prepared;
        lock (_session.Gate)
        {
            if (_session.Handle == 0)
            {
                mix.Dispose();
                stems.Release();
                return;
            }

            _heldStems.Add(stems);
            var previousSpeed = _speed;
            var previousKeyLock = _keyLock;
            _speed = mix.Speed;
            _keyLock = mix.KeyLock;
            var previousGains = (float[])_stemGains.Clone();
            mix.Gains.CopyTo(_stemGains);
            if (SendStems(stems, now: !PlayingNow()))
            {
                _hasStems = true;
                _loaded = true;
                _length = stems.Length;
                // A new stem mix starts with no loop.
                _loop = null;
            }
            else
            {
                // Nothing was lent; the track plays on as it was.
                _speed = previousSpeed;
                _keyLock = previousKeyLock;
                previousGains.CopyTo(_stemGains, 0);
            }
            mix.Dispose();
        }
    }

    public void Unload()
    {
        lock (_session.Gate)
        {
            if (_session.Handle != 0 && (_loaded || _track is not null || _heldStems.Count > 0))
                _session.Check(_session.Api.Unload(_session.Handle, _deck, out _), "unload");
            // The deck's references only: what the engine still reads is held by its loans.
            _track?.Samples.Release();
            _track = null;
            foreach (var stems in _heldStems) stems.Release();
            _heldStems.Clear();
            _loaded = false;
            _length = 0;
            ForgetPlayer();
        }
    }

    public void Dispose() => Unload();

    // Transport and controls

    public void Play() => Transport(true);

    public void Pause() => Transport(false);

    public void Seek(TimeSpan position)
    {
        lock (_session.Gate)
        {
            if (!_loaded || _session.Handle == 0) return;
            SendSeek(_rounding.Sample(position, _length, _session.SampleRate));
        }
    }

    public void SetSpeed(float speed)
    {
        lock (_session.Gate)
        {
            if (!_loaded || float.IsNaN(speed)) return;
            _speed = speed;
            if (_session.Handle != 0)
                _session.Check(_session.Api.SetSpeed(_session.Handle, _deck, speed, out _), "speed");
        }
    }

    public void SetKeyLock(bool on)
    {
        lock (_session.Gate)
        {
            if (!_loaded) return;
            _keyLock = on;
            if (_session.Handle != 0)
                _session.Check(_session.Api.SetKeyLock(_session.Handle, _deck, on, out _), "key lock");
        }
    }

    public void SetLoop(LoopRegion? loop)
    {
        lock (_session.Gate)
        {
            if (!_hasStems) return;
            _loop = loop;
            SendLoop();
        }
    }

    public void SetStemGain(int stem, float gain)
    {
        lock (_session.Gate)
        {
            if (!_hasStems || stem < 0 || stem >= StemCount) return;
            _stemGains[stem] = gain;
            if (_session.Handle != 0)
                _session.Check(_session.Api.SetStemGain(_session.Handle, _deck, stem, gain, out _), "stem gain");
        }
    }

    public void SetMasterGain(float gain)
    {
        lock (_session.Gate)
        {
            _masterGain = gain;
            if (_session.Handle != 0)
                _session.Check(_session.Api.SetMasterGain(_session.Handle, _deck, gain, out _), "master gain");
        }
    }

    public void SetCue(bool on)
    {
        lock (_session.Gate)
        {
            _cue = on;
            if (_session.Handle != 0)
                _session.Check(_session.Api.SetCue(_session.Handle, _deck, on, out _), "cue");
        }
    }

    public float TakePostFaderPeak()
    {
        lock (_session.Gate) return _session.Handle == 0 ? 0f : _session.Api.TakeDeckPeak(_session.Handle, _deck);
    }

    // Effects

    public void SetEffectParam(string effectId, int paramId, double value)
    {
        lock (_session.Gate)
        {
            int effect = IndexOf(effectId);
            if (_effects.Count == 0 || effect < 0) return;
            if (effect == _echo && paramId == BeatSyncedEffect.BeatsParamId)
            {
                var row = Row(effect, paramId);
                _echoBeats = row is { } range ? Math.Clamp(value, range.Min, range.Max) : value;
                SendEchoBeats(always: true);
                return;
            }
            if (paramId != MixParam && Row(effect, paramId) is null) return;
            _params[(effect, paramId)] = value;
            SendParam(effect, paramId, value);
        }
    }

    public void SetEffectTempo(double bpm, bool includeEcho)
    {
        lock (_session.Gate)
        {
            if (_effects.Count == 0) return;
            _tempo = bpm;
            _sentBpm = bpm > 0 ? bpm : DefaultBpm;
            if (includeEcho) _echoBpm = _sentBpm;
            SendEchoBeats(always: false);
            SendTempo(bpm);
        }
    }

    /// <summary>Kept, not sent: the C interface has no call for the fader's speed, so the engine's beat gate has only
    /// the speed of <c>sh_deck_set_speed</c> to go by, which during a scratch is the scratch's.</summary>
    public void SetTempoSpeed(float speed) => _tempoSpeed = speed;

    public void SetGrid(double? anchorSec, double beatPeriodSec)
    {
        lock (_session.Gate)
        {
            if (_effects.Count == 0) return;
            _grid = (anchorSec is not null, anchorSec ?? 0, beatPeriodSec);
            SendGrid();
        }
    }

    public void ResetEffect(string? effectId)
    {
        lock (_session.Gate)
        {
            if (_effects.Count == 0) return;
            uint target = NativeMethods.SH_ALL_EFFECTS;
            if (effectId is not null)
            {
                int effect = IndexOf(effectId);
                if (effect < 0) return;
                target = (uint)effect;
            }
            // A reset switches the effect off: a new engine must not be told it is on.
            foreach (var key in _params.Keys.ToArray())
            {
                if ((target == NativeMethods.SH_ALL_EFFECTS || key.Effect == target)
                    && Row(key.Effect, key.Param) is { Curve: EffectParamCurve.Boolean })
                    _params.Remove(key);
            }
            if (_session.Handle != 0)
                _session.Check(_session.Api.ResetEffect(_session.Handle, _deck, target, out _), "effect reset");
        }
    }

    // A new engine

    void INativeSessionMember.Capture()
    {
        _capturedPosition = PositionNow();
        _capturedPlaying = PlayingNow();
    }

    void INativeSessionMember.Replay()
    {
        _loadSeq = _playSeq = _seekSeq = 0;
        var engine = _session.Handle;
        _session.Check(_session.Api.SetMasterGain(engine, _deck, _masterGain, out _), "master gain");
        _session.Check(_session.Api.SetCue(engine, _deck, _cue, out _), "cue");
        foreach (var ((effect, param), value) in _params) SendParam(effect, param, value);
        if (_effects.Count > 0)
        {
            _sentEchoBeats = Row(_echo, BeatSyncedEffect.BeatsParamId)?.Default ?? _echoBeats;
            // The held echo tempo first, then the one the others have.
            if (_tempo is { } bpm)
            {
                SendTempo(_echoBpm);
                SendEchoBeats(always: false);
                SendTempo(bpm);
            }
            else
            {
                SendEchoBeats(always: false);
            }
            if (_grid is not null) SendGrid();
        }

        if (!_loaded) return;
        var stems = _hasStems ? _heldStems[^1] : null;
        var loop = _loop;
        if (_track is { } track) _loaded = SendTrack(track);
        if (stems is not null)
        {
            _hasStems = SendStems(stems, now: true);
            _loaded |= _hasStems;
            if (_hasStems) _length = stems.Length;
        }
        if (!_loaded) return;
        _loop = _hasStems ? loop : null;
        if (_loop is not null) SendLoop();
        SendSeek(_capturedPosition);
        SendPlay(_capturedPlaying);
    }

    // Orders, all under the session's gate with a live handle

    /// <summary>What a new player is: at the start, stopped, at unit speed, Key lock off, no stems and no loop.</summary>
    private void ForgetPlayer()
    {
        _hasStems = false;
        _loop = null;
        _speed = 1f;
        _keyLock = false;
        _stemGains.AsSpan().Fill(1f);
        _playing = false;
        _seekSample = 0;
        _loadSeq = _playSeq = _seekSeq = 0;
    }

    private bool SendTrack(AudioSamples track)
    {
        var engine = _session.Handle;
        var loan = _session.Loans.Lend(track.Samples, track.Samples.Length);
        var status = _session.Api.LoadTrack(engine, _deck, loan, out var seq);
        if (!_session.Check(status, "load"))
        {
            _session.Loans.End(loan.id);
            if (status != NativeMethods.SH_ERR_FAULTED) return false;
            // A faulted engine is replaced later, and the track is wanted on the deck then. Until it is, the old
            // engine's state is of the track before: answer with the start, stopped.
            _loadSeq = _playSeq = ulong.MaxValue;
            _playing = false;
            return true;
        }
        _loadSeq = seq;
        // What a new player is, whatever the deck had before.
        SendPlay(false);
        _session.Check(_session.Api.SetSpeed(engine, _deck, _speed, out _), "speed");
        _session.Check(_session.Api.SetKeyLock(engine, _deck, _keyLock, out _), "key lock");
        return true;
    }

    private bool SendStems(StemSamples stems, bool now)
    {
        var engine = _session.Handle;
        _session.Check(_session.Api.SetSpeed(engine, _deck, _speed, out _), "speed");
        _session.Check(_session.Api.SetKeyLock(engine, _deck, _keyLock, out _), "key lock");
        // Gains are sent on both sides of the switch: before, so that no buffer plays the stems at the wrong level;
        // after, because replacing stems that are already there starts them from unity.
        SendGains();
        Span<sh_buffer> loans =
        [
            _session.Loans.Lend(stems.Drums, stems.Length),
            _session.Loans.Lend(stems.Vocals, stems.Length),
            _session.Loans.Lend(stems.Bass, stems.Length),
            _session.Loans.Lend(stems.Other, stems.Length),
        ];
        var status = _session.Api.SwitchToStems(engine, _deck, loans, now, out var seq);
        if (!_session.Check(status, "switch to stems"))
        {
            foreach (var loan in loans) _session.Loans.End(loan.id);
            return status == NativeMethods.SH_ERR_FAULTED;
        }
        if (!_loaded) _loadSeq = seq;
        SendGains();
        return true;
    }

    private void SendGains()
    {
        for (int stem = 0; stem < StemCount; stem++)
            _session.Check(_session.Api.SetStemGain(_session.Handle, _deck, stem, _stemGains[stem], out _), "stem gain");
    }

    private void Transport(bool playing)
    {
        lock (_session.Gate)
        {
            if (!_loaded || _session.Handle == 0) return;
            SendPlay(playing);
        }
    }

    private void SendPlay(bool playing)
    {
        if (!_session.Check(_session.Api.Play(_session.Handle, _deck, playing, out var seq), "play")) return;
        _playing = playing;
        _playSeq = seq;
    }

    private void SendSeek(long sample)
    {
        if (!_session.Check(_session.Api.Seek(_session.Handle, _deck, sample, out var seq), "seek")) return;
        _seekSample = sample;
        _seekSeq = seq;
    }

    private void SendLoop()
    {
        if (_session.Handle == 0) return;
        var loop = _loop;
        _session.Check(_session.Api.SetLoop(_session.Handle, _deck, loop is not null,
            loop?.StartSample ?? 0, loop?.EndSample ?? 0, out _), "loop");
    }

    private void SendParam(int effect, int param, double value)
    {
        if (_session.Handle != 0)
            _session.Check(_session.Api.SetEffectParam(_session.Handle, _deck, effect, param, value, out _), "effect setting");
    }

    private void SendTempo(double bpm)
    {
        if (_session.Handle != 0)
            _session.Check(_session.Api.SetEffectTempo(_session.Handle, _deck, bpm, out _), "effect tempo");
    }

    private void SendGrid()
    {
        if (_session.Handle != 0 && _grid is { } grid)
            _session.Check(_session.Api.SetGrid(_session.Handle, _deck, grid.Has, grid.Anchor, grid.Period, out _), "grid");
    }

    private void SendEchoBeats(bool always)
    {
        var beats = _echoHold.Beats(_echoBeats, _echoBpm, _sentBpm, _session.SampleRate);
        if (!always && beats.Equals(_sentEchoBeats)) return;
        _sentEchoBeats = beats;
        SendParam(_echo, BeatSyncedEffect.BeatsParamId, beats);
    }

    private bool PlayingNow()
    {
        if (!_loaded || _session.Handle == 0) return false;
        var state = _session.Api.ReadDeck(_session.Handle, _deck);
        return _playSeq > state.AppliedSeq ? _playing : state.Playing;
    }

    private long PositionNow()
    {
        if (!_loaded || _session.Handle == 0) return 0;
        var state = _session.Api.ReadDeck(_session.Handle, _deck);
        if (_seekSeq > state.AppliedSeq) return _seekSample;
        return _loadSeq > state.AppliedSeq ? 0 : (long)state.Position;
    }

    private int IndexOf(string effectId)
    {
        var entries = _catalog.Entries;
        for (int i = 0; i < entries.Count; i++)
            if (entries[i].EffectId == effectId) return i;
        return -1;
    }

    private EffectParam? Row(int effect, int param)
    {
        if (effect < 0) return null;
        foreach (var row in _catalog.Entries[effect].Params)
            if (row.Id == param) return row;
        return null;
    }
}
