//! `Effects/FilterSweepEffect.cs`.
#![allow(dead_code)] // Until the unit is ported.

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
        // To port: what `OnTimingChanged` computes.
        SweepSettings {
            on: self.enabled,
            phase_step: 0.0,
        }
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<SweepSettings> {
        // To port.
        let _ = (param, value);
        None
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
    params: SweepParams,
    settings: SweepSettings,
    memory: S,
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
        Ok(Self {
            sample_rate,
            channels,
            params,
            settings,
            memory,
        })
    }

    pub fn set(&mut self, settings: SweepSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Sweep<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        // To port.
        let _ = (buf, channels);
    }

    fn reset_state(&mut self) {
        // To port.
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
