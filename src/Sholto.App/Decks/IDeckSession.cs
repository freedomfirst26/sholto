using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Decks.Previews;
using Sholto.App.Decks.Readiness;
using Sholto.App.Library;
using Sholto.Data.Decks;
using Sholto.Data.Effects;
using Sholto.Data.Loading;
using Sholto.Data.Mixer;
using Sholto.Data.PadEffects;
using Sholto.Data.Stems;

namespace Sholto.App.Decks;

/// <summary>One deck's app state and logic, headless: no Avalonia types. It is the deck's
/// <see cref="IDeckPorts"/> plus everything the app decides about it (load state, the CanPlay gate, play
/// phase and end-of-track flash, BPM multiplier, tempo range, fader pickup, stems, cue, echo, markers,
/// segments, grid edit). It publishes <see cref="DeckPlayStateChanged"/>, <see cref="StemMuteChanged"/>,
/// <see cref="DeckChannelChanged"/> and <see cref="EchoChanged"/> on the bus; it raises <see cref="Changed"/> for everything else, which
/// <see cref="DeckEventPublisher"/> republishes as bus events (what the deck view model follows). All
/// members run on the app thread.</summary>
public interface IDeckSession : IDeckPorts
{
    /// <summary>0 for deck 1, 1 for deck 2 — the Deck field of the events it publishes.</summary>
    int Index { get; }

    /// <summary>Raised for every state change; allocation-free.</summary>
    event Action<DeckChange>? Changed;

    /// <summary>Typed mirror of load-state changes.</summary>
    event Action<DeckLoadState>? LoadStateChanged;

    /// <summary>Raised when the user chose a new BPM multiplier (path, multiplier); the owner persists it.
    /// Not raised for a multiplier restored from disk by a load.</summary>
    event Action<string, double>? BpmMultiplierChosen;

    /// <summary>The user turned this deck's Key lock on or off, with the new value; not raised by
    /// <see cref="RestoreKeyLock"/>. The lifecycle remembers it per deck.</summary>
    event Action<bool>? KeyLockChosen;

    /// <summary>A scratch, brake or hold ended for a reason that was not the platter's own (a track landed, a hot cue took the
    /// deck): whoever drives the platter lets go too. Raised by <see cref="EndScratch"/>.</summary>
    event Action? ScratchEnded;

    // ---- Load ---------------------------------------------------------------------------------
    /// <summary>What the deck holds: the one place to ask whether it is ready.</summary>
    DeckContents Contents { get; }

    /// <summary>The track whose title the deck shows: during a load, the one on its way.</summary>
    Track? LoadedTrack { get; }
    DeckLoadState LoadState { get; }

    /// <summary><see cref="Contents"/> is <see cref="DeckContents.Loaded"/>: title, sound, cues and grid all belong to
    /// <see cref="LoadedTrack"/>. False from the moment a load begins, even while the old track still plays (that is
    /// <see cref="IDeckPorts.Loading"/>'s <c>IsLoaded</c>: a track is in the player).</summary>
    bool IsLoaded { get; }
    bool HasAnalysis { get; }
    bool HasStems { get; }

    /// <summary>True when the deck may start playback: loaded AND basic analysis (beat grid) present.</summary>
    bool CanPlay { get; }

    /// <summary>Show the incoming track at once and clear the previous track's derived state.</summary>
    void BeginLoad(Track track, double bpmMultiplier = 1.0);

    void LoadStreaming(Track track, string filePath, double bpmMultiplier = 1.0);

    void LoadTrack(Track track, string filePath, float[] samples, double bpmMultiplier = 1.0);

    /// <summary>As <see cref="LoadTrack(Track, string, float[], double)"/>, from decoded audio in a (pooled) buffer; the deck takes the caller's
    /// reference. By default copies to an exact array.</summary>
    void LoadTrack(Track track, string filePath, AudioSamples audio, double bpmMultiplier = 1.0)
    {
        var exact = audio.Samples.ToExactArray();
        audio.Samples.Release();
        LoadTrack(track, filePath, exact, bpmMultiplier);
    }

    /// <summary>The load begun last will not land. The deck goes back to the track that was on it before, as if the load had never
    /// been asked for; with none it is left <see cref="DeckContents.Failed"/>.</summary>
    void LoadFailed();

    void Unload();

    // ---- Transport ----------------------------------------------------------------------------
    bool IsPlaying { get; }

    /// <summary>Stopped when not playing, Ending past 90 % of the track, else Playing.</summary>
    PlayPhase PlayState { get; }

    /// <summary>The end-of-track flash phase: true while Ending and in the lit half of the flash period.
    /// Derived from the frame clock, so the controller light and the disc ring share it.</summary>
    bool EndFlashOn { get; }

    double PlayPosition { get; set; }

    /// <summary>Current playback time in seconds.</summary>
    double PlaybackSeconds { get; }

    /// <summary>Play, or pause; refused (silently) on the first press until the deck CanPlay.</summary>
    void TogglePlay();

    /// <summary>PLAY was pressed while a track loads: it starts the moment it lands.</summary>
    bool PlayWaiting { get; }

    /// <summary>PLAY while a track loads: wait for it, or stop waiting. Another load, an undo or a failed load stops it too.
    /// Nothing happens when no track is loading.</summary>
    void TogglePlayWaiting();

    /// <summary>The per-frame tick of a deck with nothing in the player, in place of <see cref="SyncPlayPosition"/>: only the
    /// waiting blink moves. Allocates nothing.</summary>
    void SyncPlayWaiting();

    /// <summary>The held button, if any, that is playing this stopped deck.</summary>
    IDeckPreview Preview { get; }

    /// <summary>The per-frame tick: follow the audio deck's transport and position, then advance the
    /// end-of-track flash from the frame clock. Allocates nothing.</summary>
    void SyncPlayPosition();

    /// <summary>Monotonic ticks (<see cref="Sholto.Data.Timing.IMonotonicClock"/> time base) at which <see cref="PlayPosition"/> was true,
    /// from the audio callback's stamp; 0 when there is none.</summary>
    long AnchorTicks { get; }

    /// <summary>The playhead is moving on its own right now: playing, and not scrubbed or scratched.</summary>
    bool IsAdvancing { get; }

    /// <summary>How fast <see cref="PlayPosition"/> grows per second while advancing: playback speed over the track's length in seconds.</summary>
    double PlayRatePerSec { get; }

    // ---- Analysis, markers, segments ----------------------------------------------------------
    TrackAnalysis Analysis { get; }

    /// <summary>The key the loaded track sounds in, key shift included, or null until key analysis lands.</summary>
    Key? LoadedKey { get; }

    double SourceBpm { get; }

    /// <summary>Time of the downbeat nearest the playhead, or -1.</summary>
    double NearestDownbeatSec();

    double[] MarkerSecs { get; }

    void SetMarkers(IReadOnlyList<double> secs);

    /// <summary>Phrase-aware sections of the loaded track; empty until basic analysis lands or when the
    /// track has no usable grid. Recomputed on every <c>BasicReady</c>, so a grid nudge moves them.</summary>
    IReadOnlyList<SongSection> Sections { get; }

    /// <summary>Where phrase lines fall, in bars from the grid's first downbeat.</summary>
    PhraseGrid PhraseGrid { get; }

    /// <summary>The grid the sections were computed on; turns a bar into seconds (<c>DownbeatAt</c>).</summary>
    Beatgrid SectionGrid { get; }

    // ---- BPM, tempo ---------------------------------------------------------------------------
    double BpmMultiplier { get; }

    /// <inheritdoc cref="IDeckTempoControl.GridBpm"/>
    double GridBpm { get; }

    /// <inheritdoc cref="IDeckTempoControl.EffectiveBpm"/>
    double EffectiveBpm { get; }

    void ToggleBpmOverride();
    void HalveBpm();
    void DoubleBpm();
    void ResetBpmMultiplier();

    /// <summary>Reset tempo and grid to the analysed detection.</summary>
    void ResetToAnalysis();

    bool IsTempoShifted { get; }

    bool WasMagnetAdjusted { get; }

    /// <summary>Retune this deck's tempo fader so its effective BPM matches <paramref name="targetBpm"/>
    /// (clamped to the fader range). False when there is nothing to do.</summary>
    bool MatchEffectiveBpm(double targetBpm);

    /// <summary>Play at <paramref name="bpm"/>, a tempo chosen on purpose, wherever the physical fader is (clamped to the
    /// fader range); soft takeover then holds it until the fader crosses it. False with no analysed tempo or no range.</summary>
    bool SetEffectiveBpm(double bpm);

    /// <summary>Where the physical tempo fader last was (0..1), even while soft takeover ignored it; NaN until it has moved.</summary>
    double PhysicalTempoPosition { get; }

    /// <summary>The tempo fader, 0..1, 0.5 = unity. User-driven: clears the magnet-adjusted flag.</summary>
    void SetTempoPosition(double pos);

    void SetTempoRange(double range);

    /// <summary>Cycle the pitch-fader range: 6 % -> 10 % -> 16 % -> WIDE -> 6 %.</summary>
    void CycleTempoRange();

    // ---- Key lock -----------------------------------------------------------------------------

    /// <summary>Key lock: tempo changes keep the track in its key. Raises <see cref="DeckChange.KeyLock"/>.</summary>
    bool KeyLock { get; }

    /// <summary>The user sets Key lock; raises <see cref="KeyLockChosen"/> when it changes.</summary>
    void SetKeyLock(bool on);

    /// <summary>The user flips Key lock; raises <see cref="KeyLockChosen"/>.</summary>
    void ToggleKeyLock();

    /// <summary>Key lock from disk: changes the deck, never raises <see cref="KeyLockChosen"/>.</summary>
    void RestoreKeyLock(bool on);

    /// <summary>Key shift: semitones above or below the track's own key. A new track starts at 0.</summary>
    int KeyShift { get; }

    /// <summary>Moves the key by this many semitones; raises <see cref="DeckChange.KeyShift"/> when it changes.</summary>
    void ShiftKey(int semitones);

    /// <summary>Back to the track's own key.</summary>
    void ResetKeyShift();

    // ---- Grid, tune editor --------------------------------------------------------------------
    bool GridEditActive { get; }

    void ToggleGridEdit();

    /// <summary>A waveform click while in grid-edit mode: first click is anchor A, second sets the grid.</summary>
    void OnGridClick(double seconds);

    /// <summary>The tune editor is open on this deck (arms the keyboard tempo/grid keys).</summary>
    bool EditOpen { get; }

    void ToggleEdit();
    void OpenEdit();
    void CloseEdit();

    // ---- EQ, filter, trim ---------------------------------------------------------------------
    /// <summary>The DJ sets one EQ band (0 low, 1 mid, 2 high), 0 to 1, 0.5 flat. Publishes
    /// <see cref="DeckChannelChanged"/> when it changes; <see cref="IDeckPorts.Effects"/> alone would not.</summary>
    void SetEq(int band, double value);

    /// <summary>The DJ sets the filter, 0 to 1, 0.5 off. Publishes as <see cref="SetEq"/> does.</summary>
    void SetFilter(double position);

    /// <summary>The DJ sets the trim, 0 to 1, 0.5 unity. Publishes as <see cref="SetEq"/> does; a track load keeps it.</summary>
    void SetTrim(double position);

    // ---- Stems --------------------------------------------------------------------------------
    bool DrumsActive { get; set; }
    bool VocalsActive { get; set; }
    bool InstrumentalActive { get; set; }
    double DrumsLevel { get; set; }
    double VocalsLevel { get; set; }
    double InstrumentalLevel { get; set; }

    // ---- Performance flags --------------------------------------------------------------------
    bool IsScrubbing { get; set; }
    bool IsScratching { get; set; }

    /// <summary>A PLAY press is spinning the deck down to a stop, as a turntable does; <see cref="IsScratching"/> is true too.</summary>
    bool IsBraking { get; set; }

    /// <summary>The scratch in flight was told by PLAY to end with the deck stopped: the brake, or a stop asked for while a hand or
    /// a spin had the record. The deck counts as a stopped one that is still moving.</summary>
    bool IsStopping { get; set; }

    /// <summary>End the scratch in flight now, whatever the platter does, with the deck playing on or standing still, and raise
    /// <see cref="ScratchEnded"/>. Nothing happens when there is none.</summary>
    void EndScratch(bool keepPlaying);

    double MagneticGlowSec { get; set; }

    // ---- Mixer, cue, echo ---------------------------------------------------------------------
    /// <summary>Channel fader 0..1, or null until measured. Unmeasured plays at unity.</summary>
    double? ChannelGain { get; set; }

    bool GainKnown { get; }

    /// <summary>Channel x crossfade gain, 0 when unmeasured.</summary>
    double EffectiveGain { get; }

    /// <summary>Measured and effectively silent.</summary>
    bool IsMuted { get; }

    void SetCrossfadeGain(float gain);

    /// <summary>True while a queued deck runs up to its entry (a phrase transition's pre-roll): it plays, but the speakers do
    /// not get it yet. Never changes <see cref="ChannelGain"/>, <see cref="EffectiveGain"/> or <see cref="IsMuted"/>, and
    /// raises no change.</summary>
    bool HeldForStart { get; set; }

    bool CueActive { get; set; }

    bool EchoActive { get; set; }

    /// <summary>The deck's beat-repeat roll: engaged while held. Setting it drives the effect and publishes
    /// <see cref="RollChanged"/>.</summary>
    bool RollActive { get; set; }

    /// <summary>The deck's bitcrusher: engaged while held. Setting it drives the effect and publishes
    /// <see cref="CrushChanged"/>.</summary>
    bool CrushActive { get; set; }

    /// <summary>The deck's trans (beat gate): engaged while held. Setting it drives the effect and publishes
    /// <see cref="TransChanged"/>.</summary>
    bool TransActive { get; set; }

    /// <summary>True while the held PAD FX1 effect <paramref name="effectId"/> (a <see cref="DeckEffectIds"/> id: Reverb, Flanger or
    /// Filter sweep) is engaged on this deck.</summary>
    bool IsPadEffectActive(string effectId);

    /// <summary>Engage or release a held PAD FX1 effect: drives the effect's enable parameter and publishes
    /// <see cref="PadEffectChanged"/>. Unknown ids do nothing.</summary>
    void SetPadEffectActive(string effectId, bool on);
}
