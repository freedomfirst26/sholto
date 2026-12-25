//! `Effects/FlangerEffect.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Effect, Samples, SetupError};

use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "flanger";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 1.0;
pub const MAX_BEATS: f64 = 32.0;
pub const DEFAULT_BEATS: f64 = 16.0;
/// Room past the longest delay for the interpolated read.
pub const GUARD_FRAMES: usize = 4;

/// The flanger's part of `PadEffectOptions`, with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct FlangerParams {
    pub min_delay_ms: f64,
    pub max_delay_ms: f64,
    pub feedback: f64,
}

impl Default for FlangerParams {
    fn default() -> Self {
        Self {
            min_delay_ms: 0.3,
            max_delay_ms: 4.0,
            feedback: 0.5,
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
pub struct FlangerSettings {
    pub on: bool,
    /// LFO cycles per frame.
    pub phase_step: f64,
}

#[derive(Clone, Debug)]
pub struct FlangerControl {
    enabled: bool,
    beats: f64,
    bpm: f64,
    sample_rate: u32,
}

impl FlangerControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            enabled: false,
            beats: DEFAULT_BEATS,
            bpm: DEFAULT_BPM,
            sample_rate,
        }
    }

    pub fn settings(&self) -> FlangerSettings {
        // To port: what `OnTimingChanged` computes.
        FlangerSettings {
            on: self.enabled,
            phase_step: 0.0,
        }
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<FlangerSettings> {
        // To port.
        let _ = (param, value);
        None
    }

    /// Zero or less means [`DEFAULT_BPM`].
    pub fn set_tempo(&mut self, bpm: f64) -> FlangerSettings {
        self.bpm = if bpm > 0.0 { bpm } else { DEFAULT_BPM };
        self.settings()
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> FlangerSettings {
        self.enabled = false;
        self.settings()
    }
}

pub struct Flanger<S> {
    sample_rate: u32,
    channels: usize,
    params: FlangerParams,
    settings: FlangerSettings,
    memory: S,
}

impl<S: Samples> Flanger<S> {
    /// Frames of one channel's line.
    pub fn capacity_frames(sample_rate: u32, params: &FlangerParams) -> usize {
        let longest = params.max_delay_ms.max(params.min_delay_ms);
        let max_delay = (longest * 0.001 * f64::from(sample_rate)) as f32;
        libm::ceil(f64::from(max_delay)) as usize + GUARD_FRAMES
    }

    pub fn memory_len(sample_rate: u32, channels: usize, params: &FlangerParams) -> usize {
        Self::capacity_frames(sample_rate, params) * channels.max(1)
    }

    pub fn new(
        sample_rate: u32,
        channels: usize,
        params: FlangerParams,
        settings: FlangerSettings,
        mut memory: S,
    ) -> Result<Self, SetupError> {
        if memory.as_mut().len() < Self::memory_len(sample_rate, channels, &params) {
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

    pub fn set(&mut self, settings: FlangerSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Flanger<S> {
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
