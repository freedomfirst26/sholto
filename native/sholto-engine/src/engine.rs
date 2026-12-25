//! The decks and buses, and what each order does to them.

use sholto_dsp::SetupError;
use sholto_dsp::bus::limiter::{LimiterParams, PeakLimiter};
use sholto_dsp::bus::mix::HeadphoneMix;
use sholto_dsp::resample::SincKernel;
use sholto_dsp::timing::TimingRecorder;

use crate::abi::sh_engine_config;
use crate::chain::{Mem, memory};
use crate::deck::{Deck, Kernel, source_params};
use crate::events::{EventSender, TapWriter};
use crate::queue::{Order, OrderKind};

/// `now_ticks` counts nanoseconds.
const TICKS_PER_SECOND: u64 = 1_000_000_000;

pub type Limiter = PeakLimiter<Mem, Box<[i64]>>;

/// The C#'s router grows its scratch for any buffer and processes it in one piece; this is how long a buffer the
/// engine takes in one piece, at least, whatever `max_block_frames` says.
const WHOLE_BUFFER_SECONDS: u32 = 1;

pub struct Engine {
    pub decks: Box<[Deck]>,
    pub kernel: Kernel,
    pub master_cue: bool,
    /// `None` until the headphones MIX knob is first turned.
    pub knob: Option<HeadphoneMix>,
    pub headroom: f32,
    pub master_limiter: Limiter,
    pub cue_limiter: Limiter,
    /// The last bus or tap order applied.
    pub bus_applied: u64,
    /// `None` when timing is off.
    pub timing: Option<TimingRecorder>,
    sample_rate: u32,
    late_multiple: f64,
    /// The most frames rendered in one piece.
    pub block_frames: usize,
}

impl Engine {
    /// All of the engine's memory is allocated here.
    pub fn new(config: &sh_engine_config) -> Result<Self, String> {
        validate(config)?;
        Self::build(config).map_err(|error| format!("the engine cannot be built: {error:?}"))
    }

    fn build(config: &sh_engine_config) -> Result<Self, SetupError> {
        let rate = config.sample_rate;
        let whole = rate.saturating_mul(WHOLE_BUFFER_SECONDS);
        let block_frames = config.max_block_frames.max(whole) as usize;
        let params = source_params(config);
        let kernel = SincKernel::new(
            &params.varispeed,
            memory(SincKernel::<Mem>::table_len(&params.varispeed)),
        )?;
        let limiter = LimiterParams {
            ceiling_db: f64::from(config.limiter_ceiling_db),
            lookahead_ms: f64::from(config.limiter_lookahead_ms),
            release_ms: f64::from(config.limiter_release_ms),
        };
        let new_limiter = || {
            PeakLimiter::new(
                rate,
                &limiter,
                memory(Limiter::floats_len(rate, &limiter)),
                vec![0_i64; Limiter::frames_len(rate, &limiter)].into_boxed_slice(),
            )
        };
        let decks = (0..config.deck_count)
            .map(|number| Deck::new(number, config, block_frames))
            .collect::<Result<Vec<_>, _>>()?
            .into_boxed_slice();
        let late_multiple = config.options.timing_late_multiple;
        let timing = (config.options.timing_enabled != 0)
            .then(|| TimingRecorder::new(rate, TICKS_PER_SECOND, late_multiple));
        Ok(Self {
            decks,
            kernel,
            master_cue: false,
            knob: None,
            headroom: config.headroom_gain,
            master_limiter: new_limiter()?,
            cue_limiter: new_limiter()?,
            bus_applied: 0,
            timing,
            sample_rate: rate,
            late_multiple,
            block_frames,
        })
    }

    /// The next buffer records no gap since the one before.
    pub fn restart_timing(&mut self) {
        if let Some(timing) = &mut self.timing {
            *timing = TimingRecorder::new(self.sample_rate, TICKS_PER_SECOND, self.late_multiple);
        }
    }

    /// Applies one order. It returns false when the order could not be applied, which the checks made on the host's
    /// side leave no known way to cause.
    pub fn apply(&mut self, order: Order, events: &mut EventSender, tap: &mut TapWriter) -> bool {
        let seq = order.seq;
        let Some(number) = order.kind.deck() else {
            self.bus_applied = seq;
            match order.kind {
                OrderKind::MasterCue { on } => self.master_cue = on,
                OrderKind::HeadphoneMix { mix } => self.knob = mix,
                OrderKind::TapArm { on } => tap.set_armed(on),
                _ => {}
            }
            return true;
        };
        let kernel = &self.kernel;
        let Some(deck) = self.decks.get_mut(number as usize) else {
            // Lent buffers go back all the same.
            match order.kind {
                OrderKind::LoadTrack { track, .. } => events.release(number, track),
                OrderKind::SwitchToStems { stems, .. } => {
                    for stem in stems {
                        events.release(number, stem);
                    }
                }
                _ => {}
            }
            return false;
        };
        deck.applied_seq = seq;
        match order.kind {
            OrderKind::LoadTrack { track, .. } => deck.load(track, events),
            OrderKind::SwitchToStems { stems, now, .. } => {
                deck.switch_to_stems(stems, now, kernel, events);
            }
            OrderKind::Unload { .. } => deck.unload(events),
            OrderKind::Play { playing, .. } => deck.play(playing),
            OrderKind::Seek { sample, .. } => deck.seek(sample),
            OrderKind::Speed { speed, .. } => deck.set_speed(speed),
            OrderKind::TempoSpeed { speed, .. } => deck.set_tempo_speed(speed),
            OrderKind::KeyLock { on, .. } => deck.set_key_lock(on),
            OrderKind::Loop { bounds, .. } => deck.set_loop(bounds),
            OrderKind::StemGain { stem, gain, .. } => deck.set_stem_gain(stem, gain),
            OrderKind::MasterGain { gain, .. } => deck.master_gain = gain,
            OrderKind::Cue { on, .. } => deck.cue = on,
            OrderKind::EffectSettings { settings, .. } => deck.chain().set(settings),
            OrderKind::EffectMix { effect, mix, .. } => deck.chain().set_mix(effect, mix),
            OrderKind::EffectClear { effect, .. } => deck.chain().request_reset(effect),
            // Only carries its number.
            OrderKind::Nothing { .. } => {}
            // Turned into the three above by the control side; the rest are the buses'.
            OrderKind::EffectParam { .. }
            | OrderKind::EffectTempo { .. }
            | OrderKind::Grid { .. }
            | OrderKind::EffectReset { .. }
            | OrderKind::MasterCue { .. }
            | OrderKind::HeadphoneMix { .. }
            | OrderKind::TapArm { .. } => return false,
        }
        true
    }
}

/// What `abi.rs` does not check: every value that sizes memory or could make a unit panic or run for ever.
fn validate(config: &sh_engine_config) -> Result<(), String> {
    let o = &config.options;
    let within = |name: &str, value: f64, low: f64, high: f64| {
        // A not-a-number is in no range.
        if (low..=high).contains(&value) {
            Ok(())
        } else {
            Err(format!("{name} out of range"))
        }
    };
    within("headroom_gain", config.headroom_gain.into(), 0.0, 16.0)?;
    within(
        "limiter_ceiling_db",
        config.limiter_ceiling_db.into(),
        -60.0,
        24.0,
    )?;
    within(
        "limiter_lookahead_ms",
        config.limiter_lookahead_ms.into(),
        0.0,
        100.0,
    )?;
    within(
        "limiter_release_ms",
        config.limiter_release_ms.into(),
        0.0,
        60_000.0,
    )?;
    within("varispeed_max_speed", o.varispeed_max_speed, 1.0, 64.0)?;
    within("varispeed_sinc_cutoff", o.varispeed_sinc_cutoff, 0.0, 1.0)?;
    within(
        "varispeed_sinc_kaiser_beta",
        o.varispeed_sinc_kaiser_beta,
        0.0,
        50.0,
    )?;
    within(
        "varispeed_sinc_taps",
        o.varispeed_sinc_taps.into(),
        1.0,
        512.0,
    )?;
    within(
        "varispeed_sinc_phases",
        o.varispeed_sinc_phases.into(),
        1.0,
        4096.0,
    )?;
    within(
        "key_lock_window_frames",
        o.key_lock_window_frames.into(),
        4.0,
        96_000.0,
    )?;
    within(
        "key_lock_search_frames",
        o.key_lock_search_frames.into(),
        0.0,
        48_000.0,
    )?;
    within(
        "key_lock_correlation_decimation",
        o.key_lock_correlation_decimation.into(),
        1.0,
        f64::from(o.key_lock_window_frames / 2),
    )?;
    within("key_lock_min_speed", o.key_lock_min_speed, 0.0, 64.0)?;
    within("key_lock_max_speed", o.key_lock_max_speed, 0.0, 64.0)?;
    within("loop_fade_ms", o.loop_fade_ms, 0.0, 1000.0)?;
    within("trim_max_db", o.trim_max_db, -60.0, 60.0)?;
    within("drive_reference", o.drive_reference, 1e-6, 1e6)?;
    within("reverb_min_seconds", o.reverb_min_seconds, 1e-3, 600.0)?;
    within(
        "reverb_max_seconds",
        o.reverb_max_seconds,
        o.reverb_min_seconds,
        600.0,
    )?;
    within("reverb_damping", o.reverb_damping, 0.0, 1.0)?;
    within("reverb_wet_gain", o.reverb_wet_gain, 0.0, 16.0)?;
    within("reverb_input_gain", o.reverb_input_gain, 0.0, 16.0)?;
    within("flanger_min_delay_ms", o.flanger_min_delay_ms, 0.0, 1000.0)?;
    within("flanger_max_delay_ms", o.flanger_max_delay_ms, 0.0, 1000.0)?;
    within("flanger_feedback", o.flanger_feedback, -1.0, 1.0)?;
    within("filter_resonance", o.filter_resonance, 0.0, 100.0)?;
    within("filter_min_hz", o.filter_min_hz, 0.0, 192_000.0)?;
    within("filter_max_hz", o.filter_max_hz, 3.0, 192_000.0)?;
    within("timing_late_multiple", o.timing_late_multiple, 0.0, 1e9)
}
