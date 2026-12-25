//! `Mixing/DjFilter.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Effect, Samples, SetupError};

use super::{EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "filter";

pub const PARAMS: &[EffectParam] = &[
    EffectParam {
        id: 0,
        name: "Position",
        min: 0.0,
        max: 1.0,
        default: 0.5,
        curve: ParamCurve::Linear,
    },
    MIX_PARAM,
];

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum FilterMode {
    Bypass,
    LowPass,
    HighPass,
}

/// The settings of this effect.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct FilterCoeffs {
    pub mode: FilterMode,
    pub g: f32,
    pub k: f32,
    pub a1: f32,
    pub a2: f32,
    pub a3: f32,
}

impl FilterCoeffs {
    pub const BYPASS: FilterCoeffs = FilterCoeffs {
        mode: FilterMode::Bypass,
        g: 0.0,
        k: 0.0,
        a1: 0.0,
        a2: 0.0,
        a3: 0.0,
    };
}

#[derive(Clone, Debug)]
pub struct ColorFilterControl {
    sample_rate: u32,
    designed_position: f32,
    coeffs: FilterCoeffs,
}

impl ColorFilterControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            sample_rate,
            designed_position: -1.0,
            coeffs: FilterCoeffs::BYPASS,
        }
    }

    pub fn settings(&self) -> FilterCoeffs {
        self.coeffs
    }

    /// `None` when the position has not moved enough to redesign.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<FilterCoeffs> {
        // To port.
        let _ = (param, value);
        None
    }
}

pub struct ColorFilter<S> {
    channels: usize,
    drive: f32,
    settings: FilterCoeffs,
    /// The two integrators per channel.
    state: S,
}

impl<S: Samples> ColorFilter<S> {
    pub fn state_len(channels: usize) -> usize {
        2 * channels.max(1)
    }

    /// `input_reference` is `EffectDriveOptions.InputReference`.
    pub fn new(
        channels: usize,
        input_reference: f32,
        settings: FilterCoeffs,
        mut state: S,
    ) -> Result<Self, SetupError> {
        if state.as_mut().len() < Self::state_len(channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self {
            channels,
            drive: 2.0 * input_reference,
            settings,
            state,
        })
    }

    pub fn set(&mut self, settings: FilterCoeffs) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for ColorFilter<S> {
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
