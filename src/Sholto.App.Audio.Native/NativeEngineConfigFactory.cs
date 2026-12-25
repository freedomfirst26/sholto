using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.Timing;
using Sholto.App.Dsp;

namespace Sholto.App.Audio.Native;

/// <summary>The engine's configuration from the same options the C# engine is built from.</summary>
internal sealed unsafe class NativeEngineConfigFactory(
    IOptions<GainStagingOptions> gain,
    IOptions<VarispeedOptions> varispeed,
    IOptions<KeyLockOptions> keyLock,
    IOptions<LoopOptions> loop,
    IOptions<TrimOptions> trim,
    IOptions<EffectDriveOptions> drive,
    IOptions<PadEffectOptions> pad,
    IOptions<AudioTimingOptions> timing,
    IOptions<MixRecordingOptions> recording) : INativeEngineConfigFactory
{
    // The app has two decks.
    private const int DeckCount = 2;
    // The most frames one sh_render call may ask for; a device's buffers are not affected.
    private const int MaxRenderFrames = 4800;

    private readonly GainStagingOptions _gain = gain.Value;
    private readonly VarispeedOptions _varispeed = varispeed.Value;
    private readonly KeyLockOptions _keyLock = keyLock.Value;
    private readonly LoopOptions _loop = loop.Value;
    private readonly TrimOptions _trim = trim.Value;
    private readonly EffectDriveOptions _drive = drive.Value;
    private readonly PadEffectOptions _pad = pad.Value;
    private readonly AudioTimingOptions _timing = timing.Value;
    private readonly MixRecordingOptions _recording = recording.Value;

    public sh_engine_config Create() => new()
    {
        struct_size = (uint)sizeof(sh_engine_config),
        sample_rate = (uint)AudioFileDecoder.TargetSampleRate,
        deck_count = DeckCount,
        max_block_frames = MaxRenderFrames,
        tap_ring_frames = (uint)(Math.Max(1, _recording.RingSeconds) * AudioFileDecoder.TargetSampleRate),
        headroom_gain = (float)_gain.HeadroomDb.DbToGain(),
        limiter_ceiling_db = (float)_gain.LimiterCeilingDb,
        limiter_lookahead_ms = (float)_gain.LimiterLookaheadMs,
        limiter_release_ms = (float)_gain.LimiterReleaseMs,
        options = new sh_options
        {
            varispeed_max_speed = _varispeed.MaxSpeed,
            varispeed_sinc_cutoff = _varispeed.SincCutoff,
            varispeed_sinc_kaiser_beta = _varispeed.SincKaiserBeta,
            key_lock_min_speed = _keyLock.MinSpeed,
            key_lock_max_speed = _keyLock.MaxSpeed,
            loop_fade_ms = _loop.FadeMs,
            trim_max_db = _trim.MaxDb,
            drive_reference = _drive.InputReference,
            reverb_min_seconds = _pad.ReverbMinSeconds,
            reverb_max_seconds = _pad.ReverbMaxSeconds,
            reverb_damping = _pad.ReverbDamping,
            reverb_wet_gain = _pad.ReverbWetGain,
            reverb_input_gain = _pad.ReverbInputGain,
            flanger_min_delay_ms = _pad.FlangerMinDelayMs,
            flanger_max_delay_ms = _pad.FlangerMaxDelayMs,
            flanger_feedback = _pad.FlangerFeedback,
            filter_resonance = _pad.FilterResonance,
            filter_min_hz = _pad.FilterMinHz,
            filter_max_hz = _pad.FilterMaxHz,
            timing_bucket_width_ms = _timing.BucketWidthMs,
            timing_late_multiple = _timing.LateGapBufferMultiple,
            varispeed_sinc_taps = (uint)_varispeed.SincTaps,
            varispeed_sinc_phases = (uint)_varispeed.SincPhases,
            key_lock_window_frames = (uint)_keyLock.WindowFrames,
            key_lock_search_frames = (uint)_keyLock.SearchFrames,
            key_lock_correlation_decimation = (uint)_keyLock.CorrelationDecimation,
            timing_callback_bucket_count = (uint)_timing.CallbackBucketCount,
            timing_gap_bucket_count = (uint)_timing.GapBucketCount,
            timing_enabled = _timing.Enabled ? 1u : 0u,
        },
    };
}
