//! `Effects/FilterSweepEffect.cs`: a resonant low-pass (a TPT state-variable filter) whose cutoff a raised-cosine LFO
//! sweeps down from the top and back, evenly in log frequency. Each switch-on starts at the top. Switching ramps between
//! dry and filtered over 5 ms; once fully off, the output is exactly the input.

use core::f64::consts::PI;

use crate::maths::{maxf, minf};
use crate::{Effect, Samples, SetupError};

use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "filtersweep";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 1.0;
pub const MAX_BEATS: f64 = 32.0;
pub const DEFAULT_BEATS: f64 = 8.0;
/// How often the cutoff moves.
pub const COEFFICIENT_FRAMES: i32 = 16;
/// Keeps the cutoff under Nyquist.
pub const MAX_CUTOFF_FRACTION: f64 = 0.45;
/// Declick guard, not a tunable (the output stage's 5 ms ramp).
const RAMP_SECONDS: f64 = 0.005;
const MIN_RESONANCE: f64 = 0.1;

/// The sweep's part of `PadEffectOptions`, with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct SweepParams {
    pub resonance: f64,
    pub min_hz: f64,
    pub max_hz: f64,
}

impl Default for SweepParams {
    fn default() -> Self {
        Self {
            resonance: 1.5,
            min_hz: 150.0,
            max_hz: 10000.0,
        }
    }
}

pub const PARAMS: &[EffectParam] = &[
    EffectParam {
        id: ENABLED_PARAM,
        name: "Enabled",
        min: 0.0,
        max: 1.0,
        default: 0.0,
        curve: ParamCurve::Boolean,
    },
    EffectParam {
        id: BEATS_PARAM,
        name: "Beats",
        min: MIN_BEATS,
        max: MAX_BEATS,
        default: DEFAULT_BEATS,
        curve: ParamCurve::Linear,
    },
    MIX_PARAM,
];

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct SweepSettings {
    pub on: bool,
    /// LFO cycles per frame.
    pub phase_step: f64,
}

#[derive(Clone, Debug)]
pub struct SweepControl {
    enabled: bool,
    beats: f64,
    bpm: f64,
    sample_rate: u32,
}

impl SweepControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            enabled: false,
            beats: DEFAULT_BEATS,
            bpm: DEFAULT_BPM,
            sample_rate,
        }
    }

    pub fn settings(&self) -> SweepSettings {
        let period_seconds = self.beats * 60.0 / self.bpm;
        SweepSettings {
            on: self.enabled,
            phase_step: 1.0 / (period_seconds * f64::from(self.sample_rate)),
        }
    }

    /// `None` for a parameter that is not the effect's own. A not-a-number length stays one, as `Math.Clamp` leaves it.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<SweepSettings> {
        match param {
            ENABLED_PARAM => self.enabled = value != 0.0,
            BEATS_PARAM => self.beats = value.clamp(MIN_BEATS, MAX_BEATS),
            _ => return None,
        }
        Some(self.settings())
    }

    /// Zero or less means [`DEFAULT_BPM`].
    pub fn set_tempo(&mut self, bpm: f64) -> SweepSettings {
        self.bpm = if bpm > 0.0 { bpm } else { DEFAULT_BPM };
        self.settings()
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> SweepSettings {
        self.enabled = false;
        self.settings()
    }
}

pub struct Sweep<S> {
    sample_rate: u32,
    channels: usize,
    settings: SweepSettings,
    /// The two integrators, `[ic1, ic2]` per channel.
    memory: S,
    k: f64,
    log_min: f64,
    log_span: f64,
    ramp_step: f32,
    phase: f64,
    wet: f32,
    was_on: bool,
    coef_countdown: i32,
    coefs: Coefficients,
}

#[derive(Clone, Copy, Default)]
struct Coefficients {
    a1: f32,
    a2: f32,
    a3: f32,
}

impl<S: Samples> Sweep<S> {
    /// The two integrators per channel.
    pub fn memory_len(channels: usize) -> usize {
        2 * channels.max(1)
    }

    pub fn new(
        sample_rate: u32,
        channels: usize,
        params: SweepParams,
        settings: SweepSettings,
        mut memory: S,
    ) -> Result<Self, SetupError> {
        if memory.as_mut().len() < Self::memory_len(channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        // `Math.Max`, `Min` and `Clamp`: a not-a-number passes through all three.
        let resonance = if params.resonance < MIN_RESONANCE {
            MIN_RESONANCE
        } else {
            params.resonance
        };
        let ceiling = f64::from(sample_rate) * MAX_CUTOFF_FRACTION;
        let top = if params.max_hz > ceiling {
            ceiling
        } else {
            params.max_hz
        };
        // `Math.Clamp(min, 1, top)` throws when the top is under 1 Hz.
        if top < 1.0 {
            return Err(SetupError::BadParameter);
        }
        let bottom = if params.min_hz < 1.0 {
            1.0
        } else if params.min_hz > top {
            top
        } else {
            params.min_hz
        };
        let log_min = crate::maths::log(bottom);
        let ramp_frames = (libm::rint(RAMP_SECONDS * f64::from(sample_rate)) as i32).max(1);
        let mut sweep = Self {
            sample_rate,
            channels: channels.max(1),
            settings,
            memory,
            k: 1.0 / resonance,
            log_min,
            log_span: crate::maths::log(top) - log_min,
            ramp_step: 1.0 / ramp_frames as f32,
            phase: 0.0,
            wet: 0.0,
            was_on: false,
            coef_countdown: 0,
            coefs: Coefficients::default(),
        };
        sweep.reset_state();
        Ok(sweep)
    }

    pub fn set(&mut self, settings: SweepSettings) {
        self.settings = settings;
    }

    fn coefficients(&self, phase: f64) -> Coefficients {
        // 1 at the cycle's ends, 0 in the middle.
        let c = 0.5 * (1.0 + crate::maths::cos(2.0 * PI * phase));
        let hz = crate::maths::exp(self.log_min + self.log_span * c);
        let g = crate::maths::tan(PI * hz / f64::from(self.sample_rate));
        let a1 = 1.0 / (1.0 + g * (g + self.k));
        Coefficients {
            a1: a1 as f32,
            a2: (g * a1) as f32,
            a3: (g * g * a1) as f32,
        }
    }
}

impl<S: Samples> Effect for Sweep<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        let on = self.settings.on;
        if on && !self.was_on && self.wet == 0.0 {
            self.memory.as_mut().fill(0.0);
            self.phase = 0.0;
            self.coef_countdown = 0;
        }
        self.was_on = on;
        if (!on && self.wet == 0.0) || channels == 0 {
            return;
        }

        let step = self.settings.phase_step;
        let target: f32 = if on { 1.0 } else { 0.0 };
        let mut wet = self.wet;
        let mut phase = self.phase;
        for frame in buf.chunks_exact_mut(channels) {
            let due = self.coef_countdown <= 0;
            self.coef_countdown -= 1;
            if due {
                self.coefs = self.coefficients(phase);
                self.coef_countdown = COEFFICIENT_FRAMES - 1;
            }
            if wet < target {
                wet = minf(target, wet + self.ramp_step);
            } else if wet > target {
                wet = maxf(target, wet - self.ramp_step);
            }

            let Coefficients { a1, a2, a3 } = self.coefs;
            for (state, sample) in self
                .memory
                .as_mut()
                .chunks_exact_mut(2)
                .take(self.channels)
                .zip(frame.iter_mut())
            {
                let [s1, s2] = state else { continue };
                let x = *sample;
                let ic1 = *s1;
                let ic2 = *s2;
                let v3 = x - ic2;
                let v1 = a1 * ic1 + a2 * v3;
                let v2 = ic2 + a2 * ic1 + a3 * v3;
                *s1 = 2.0 * v1 - ic1;
                *s2 = 2.0 * v2 - ic2;
                *sample = x + (v2 - x) * wet;
            }

            phase += step;
            if phase >= 1.0 {
                phase -= 1.0;
            }
        }
        self.wet = wet;
        self.phase = phase;
    }

    fn reset_state(&mut self) {
        self.memory.as_mut().fill(0.0);
        self.phase = 0.0;
        self.wet = 0.0;
        self.was_on = false;
        self.coef_countdown = 0;
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
