//! `Mixing/BiquadEq3Band.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Effect, Samples, SetupError};

use super::{EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "eq3";
/// `WaveformBandFrequencies`.
pub const LOW_MID_HZ: f32 = 250.0;
pub const MID_HIGH_HZ: f32 = 4000.0;
/// Two second-order sections for each of low, high, and the two halves of mid.
pub const BIQUADS: usize = 8;

const fn band(id: u32, name: &'static str) -> EffectParam {
    EffectParam {
        id,
        name,
        min: 0.0,
        max: 2.0,
        default: 1.0,
        curve: ParamCurve::Linear,
    }
}

pub const PARAMS: &[EffectParam] = &[band(0, "Low"), band(1, "Mid"), band(2, "High"), MIX_PARAM];

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct EqSettings {
    /// Linear gains for low, mid and high.
    pub gains: [f32; 3],
}

#[derive(Clone, Debug)]
pub struct EqControl {
    settings: EqSettings,
}

impl Default for EqControl {
    fn default() -> Self {
        Self {
            settings: EqSettings { gains: [1.0; 3] },
        }
    }
}

impl EqControl {
    pub fn settings(&self) -> EqSettings {
        self.settings
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<EqSettings> {
        // To port.
        let _ = (param, value);
        None
    }
}

pub struct Eq<S> {
    sample_rate: u32,
    channels: usize,
    settings: EqSettings,
    /// z1 and z2 per biquad per channel.
    state: S,
}

impl<S: Samples> Eq<S> {
    pub fn state_len(channels: usize) -> usize {
        BIQUADS * 2 * channels.max(1)
    }

    pub fn new(
        sample_rate: u32,
        channels: usize,
        settings: EqSettings,
        mut state: S,
    ) -> Result<Self, SetupError> {
        if state.as_mut().len() < Self::state_len(channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        // To port: the coefficient design.
        Ok(Self {
            sample_rate,
            channels,
            settings,
            state,
        })
    }

    pub fn set(&mut self, settings: EqSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Eq<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        // To port.
        let _ = (buf, channels);
    }

    fn reset_state(&mut self) {
        // To port.
    }

    fn skip_at_mix_zero(&self) -> bool {
        true
    }
}
