//! `Effects/TrimEffect.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::Effect;

use super::{EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "trim";
pub const POSITION_PARAM: u32 = 1;
pub const AUTO_GAIN_PARAM: u32 = 2;
pub const AUTO_GAIN_LIMIT_DB: f64 = 24.0;
pub const DEFAULT_POSITION: f64 = 0.5;
/// `TrimOptions.MaxDb`.
pub const DEFAULT_MAX_DB: f64 = 12.0;

pub const PARAMS: &[EffectParam] = &[
    EffectParam {
        id: POSITION_PARAM,
        name: "Position",
        min: 0.0,
        max: 1.0,
        default: DEFAULT_POSITION,
        curve: ParamCurve::Linear,
    },
    EffectParam {
        id: AUTO_GAIN_PARAM,
        name: "AutoGain",
        min: -AUTO_GAIN_LIMIT_DB,
        max: AUTO_GAIN_LIMIT_DB,
        default: 0.0,
        curve: ParamCurve::Linear,
    },
    MIX_PARAM,
];

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct TrimSettings {
    /// Knob gain times auto gain, linear.
    pub target_gain: f32,
}

#[derive(Clone, Debug)]
pub struct TrimControl {
    max_db: f64,
    knob_gain: f32,
    auto_gain: f32,
}

impl TrimControl {
    pub fn new(max_db: f64) -> Self {
        Self {
            max_db,
            knob_gain: 1.0,
            auto_gain: 1.0,
        }
    }

    pub fn settings(&self) -> TrimSettings {
        TrimSettings {
            target_gain: self.knob_gain * self.auto_gain,
        }
    }

    /// `None` when nothing changes (unknown id, not-a-number). The mix parameter is the output stage's.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<TrimSettings> {
        // To port.
        let _ = (param, value);
        None
    }
}

pub struct Trim {
    sample_rate: u32,
    settings: TrimSettings,
}

impl Trim {
    pub fn new(sample_rate: u32, settings: TrimSettings) -> Self {
        Self {
            sample_rate,
            settings,
        }
    }

    pub fn set(&mut self, settings: TrimSettings) {
        self.settings = settings;
    }
}

impl Effect for Trim {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        // To port.
        let _ = (buf, channels);
    }

    fn reset_state(&mut self) {
        // The knob is a physical position, not signal state.
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
