//! `Effects/EchoEffect.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Effect, Samples, SetupError};

use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "echo";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 0.125;
pub const MAX_BEATS: f64 = 4.0;
pub const DEFAULT_BEATS: f64 = 0.5;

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
pub struct EchoSettings {
    pub on: bool,
    pub delay_samples: usize,
}

#[derive(Clone, Debug)]
pub struct EchoControl {
    enabled: bool,
    beats: f64,
    bpm: f64,
    sample_rate: u32,
}

impl EchoControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            enabled: false,
            beats: DEFAULT_BEATS,
            bpm: DEFAULT_BPM,
            sample_rate,
        }
    }

    pub fn settings(&self) -> EchoSettings {
        // To port: what `OnTimingChanged` computes.
        EchoSettings {
            on: self.enabled,
            delay_samples: 1,
        }
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<EchoSettings> {
        // To port.
        let _ = (param, value);
        None
    }

    /// Zero or less means [`DEFAULT_BPM`].
    pub fn set_tempo(&mut self, bpm: f64) -> EchoSettings {
        self.bpm = if bpm > 0.0 { bpm } else { DEFAULT_BPM };
        self.settings()
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> EchoSettings {
        self.enabled = false;
        self.settings()
    }
}

pub struct Echo<S> {
    sample_rate: u32,
    channels: usize,
    settings: EchoSettings,
    memory: S,
}

impl<S: Samples> Echo<S> {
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
        settings: EchoSettings,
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

    pub fn set(&mut self, settings: EchoSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Echo<S> {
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
