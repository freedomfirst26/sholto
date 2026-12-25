//! `Effects/CrushEffect.cs`.

use crate::maths::{expf, powf};
use crate::{Effect, Samples, SetupError};

use super::tempo::five_ms_gain_alpha;
use super::{EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "crush";
pub const ENABLED_PARAM: u32 = 0;
pub const AMOUNT_PARAM: u32 = 1;
pub const DEFAULT_AMOUNT: f32 = 0.5;

/// The two ends of the Amount sweep.
const MAX_BITS: f32 = 8.0;
const MIN_BITS: f32 = 3.0;
const MIN_HOLD: f32 = 4.0;
const MAX_HOLD: f32 = 16.0;
/// Smoothing of the Amount knob.
const AMOUNT_SMOOTH_SECONDS: f32 = 0.02;
const SNAP_EPSILON: f32 = 1e-5;
/// A float one-pole stalls about 1e-4 short of the knob's target, so its snap is wider.
const AMOUNT_SNAP_EPSILON: f32 = 1e-3;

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

    /// `None` for an id that is not this half's, and for a not-a-number Amount. A not-a-number switches on, as in
    /// the C#.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<CrushSettings> {
        match param {
            ENABLED_PARAM => self.settings.on = value != 0.0,
            AMOUNT_PARAM if !value.is_nan() => {
                self.settings.amount_target = value.clamp(0.0, 1.0) as f32;
            }
            _ => return None,
        }
        Some(self.settings)
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> CrushSettings {
        self.settings.on = false;
        self.settings
    }
}

/// Bitcrusher: bit depth and sample rate come down together with one Amount. The knob is smoothed and switching
/// ramps, so neither clicks. Off and settled it leaves the buffer alone.
pub struct Crush<S> {
    channels: usize,
    reference: f32,
    settings: CrushSettings,
    /// The sampled and quantised value per channel.
    held: S,
    gain_alpha: f32,
    amount_alpha: f32,
    gain: f32,
    amount: f32,
    /// At 1 or more the next frame is captured.
    phase: f32,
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
        held.as_mut().fill(0.0);
        Ok(Self {
            channels,
            reference: input_reference,
            settings,
            held,
            gain_alpha: five_ms_gain_alpha(sample_rate),
            amount_alpha: 1.0 - expf(-1.0 / (AMOUNT_SMOOTH_SECONDS * sample_rate as f32)),
            gain: 0.0,
            // The knob glides from the default, whatever the settings say it should be.
            amount: DEFAULT_AMOUNT,
            phase: 1.0,
        })
    }

    pub fn set(&mut self, settings: CrushSettings) {
        self.settings = settings;
    }
}

/// Bit depth for a knob position.
fn bits_for(amount: f32) -> f32 {
    MAX_BITS - (MAX_BITS - MIN_BITS) * amount
}

/// Input frames per held frame for a knob position.
fn hold_for(amount: f32) -> f32 {
    MIN_HOLD * powf(MAX_HOLD / MIN_HOLD, amount)
}

impl<S: Samples> Effect for Crush<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        let on = self.settings.on;
        let target_gain = if on { 1.0 } else { 0.0 };
        let mut gain = self.gain;
        if !on && gain < SNAP_EPSILON {
            self.gain = 0.0;
            return;
        }
        if channels == 0 {
            return;
        }

        let amount_target = self.settings.amount_target;
        let mut amount = self.amount;
        let mut phase = self.phase;
        let held_count = self.channels.max(1);
        let held = self.held.as_mut();

        for frame in buf.chunks_exact_mut(channels) {
            gain += (target_gain - gain) * self.gain_alpha;
            if libm::fabsf(target_gain - gain) < SNAP_EPSILON {
                gain = target_gain; // a one-pole never lands; settle it
            }
            amount += (amount_target - amount) * self.amount_alpha;
            if libm::fabsf(amount_target - amount) < AMOUNT_SNAP_EPSILON {
                amount = amount_target;
            }

            phase += 1.0 / hold_for(amount);
            if phase >= 1.0 {
                phase -= 1.0;
                if phase >= 1.0 {
                    phase = 0.0;
                }
                let half = powf(2.0, bits_for(amount) - 1.0) * self.reference;
                for (kept, sample) in held.iter_mut().take(held_count).zip(frame.iter()) {
                    *kept = libm::floorf(*sample * half + 0.5) / half;
                }
            }

            for (kept, sample) in held.iter().take(held_count).zip(frame.iter_mut()) {
                let input = *sample;
                *sample = input + (*kept - input) * gain;
            }
        }

        self.gain = gain;
        self.amount = amount;
        self.phase = phase;
    }

    fn reset_state(&mut self) {
        self.gain = 0.0;
        self.phase = 1.0;
        self.held.as_mut().fill(0.0);
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
