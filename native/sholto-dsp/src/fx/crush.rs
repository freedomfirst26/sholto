//! `Effects/CrushEffect.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Effect, Samples, SetupError};

use super::{EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "crush";
pub const ENABLED_PARAM: u32 = 0;
pub const AMOUNT_PARAM: u32 = 1;
pub const DEFAULT_AMOUNT: f32 = 0.5;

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
        id: AMOUNT_PARAM,
        name: "Amount",
        min: 0.0,
        max: 1.0,
        default: DEFAULT_AMOUNT as f64,
        curve: ParamCurve::Linear,
    },
    MIX_PARAM,
];

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct CrushSettings {
    pub on: bool,
    pub amount_target: f32,
}

#[derive(Clone, Debug)]
pub struct CrushControl {
    settings: CrushSettings,
}

impl Default for CrushControl {
    fn default() -> Self {
        Self {
            settings: CrushSettings {
                on: false,
                amount_target: DEFAULT_AMOUNT,
            },
        }
    }
}

impl CrushControl {
    pub fn settings(&self) -> CrushSettings {
        self.settings
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<CrushSettings> {
        // To port.
        let _ = (param, value);
        None
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> CrushSettings {
        self.settings.on = false;
        self.settings
    }
}

pub struct Crush<S> {
    sample_rate: u32,
    channels: usize,
    reference: f32,
    settings: CrushSettings,
    /// The sampled and quantised value per channel.
    held: S,
}

impl<S: Samples> Crush<S> {
    pub fn held_len(channels: usize) -> usize {
        channels.max(1)
    }

    /// `input_reference` is `EffectDriveOptions.InputReference`.
    pub fn new(
        sample_rate: u32,
        channels: usize,
        input_reference: f32,
        settings: CrushSettings,
        mut held: S,
    ) -> Result<Self, SetupError> {
        if held.as_mut().len() < Self::held_len(channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self {
            sample_rate,
            channels,
            reference: input_reference,
            settings,
            held,
        })
    }

    pub fn set(&mut self, settings: CrushSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Crush<S> {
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
