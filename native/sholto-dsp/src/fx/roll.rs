//! `Effects/BeatRepeatEffect.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Effect, Samples, SetupError};

use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "roll";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 0.0625;
pub const MAX_BEATS: f64 = 4.0;
pub const DEFAULT_BEATS: f64 = 0.25;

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
pub struct RollSettings {
    pub on: bool,
    pub period_samples: usize,
}

#[derive(Clone, Debug)]
pub struct RollControl {
    enabled: bool,
    beats: f64,
    bpm: f64,
    sample_rate: u32,
}

impl RollControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            enabled: false,
            beats: DEFAULT_BEATS,
            bpm: DEFAULT_BPM,
            sample_rate,
        }
    }

    pub fn settings(&self) -> RollSettings {
        // To port: what `OnTimingChanged` computes.
        RollSettings {
            on: self.enabled,
            period_samples: 1,
        }
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<RollSettings> {
        // To port.
        let _ = (param, value);
        None
    }

    /// Zero or less means [`DEFAULT_BPM`].
    pub fn set_tempo(&mut self, bpm: f64) -> RollSettings {
        self.bpm = if bpm > 0.0 { bpm } else { DEFAULT_BPM };
        self.settings()
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> RollSettings {
        self.enabled = false;
        self.settings()
    }
}

pub struct Roll<S> {
    sample_rate: u32,
    channels: usize,
    settings: RollSettings,
    memory: S,
}

impl<S: Samples> Roll<S> {
    /// Frames of one channel's line: 4 s.
    pub fn capacity_frames(sample_rate: u32) -> usize {
        sample_rate as usize * 4
    }

    pub fn memory_len(sample_rate: u32, channels: usize) -> usize {
        Self::capacity_frames(sample_rate) * channels.max(1)
    }

    pub fn new(
        sample_rate: u32,
        channels: usize,
        settings: RollSettings,
        mut memory: S,
    ) -> Result<Self, SetupError> {
        if memory.as_mut().len() < Self::memory_len(sample_rate, channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self {
            sample_rate,
            channels,
            settings,
            memory,
        })
    }

    pub fn set(&mut self, settings: RollSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Roll<S> {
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
