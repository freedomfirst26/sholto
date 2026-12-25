//! `Effects/TrimEffect.cs`.

use crate::Effect;
use crate::maths::expf;

use super::smooth::db_to_gain;
use super::{EffectParam, MIX_PARAM, ParamCurve};

/// Smoothing of the gain (declick guard, not a DJ-tunable value).
const SMOOTH_SECONDS: f32 = 0.01;
const SNAP_EPSILON: f32 = 1e-5;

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
        match param {
            POSITION_PARAM if !value.is_nan() => {
                self.knob_gain = self.gain_for(value.clamp(0.0, 1.0));
            }
            AUTO_GAIN_PARAM if !value.is_nan() => {
                let db = value.clamp(-AUTO_GAIN_LIMIT_DB, AUTO_GAIN_LIMIT_DB);
                self.auto_gain = db_to_gain(db) as f32;
            }
            _ => return None,
        }
        Some(self.settings())
    }

    /// Below the centre the gain is linear in amplitude, so the bottom is silence; above it, linear in dB.
    fn gain_for(&self, position: f64) -> f32 {
        if position >= DEFAULT_POSITION {
            db_to_gain(self.max_db * (position - DEFAULT_POSITION) * 2.0) as f32
        } else {
            (position * 2.0) as f32
        }
    }
}

pub struct Trim {
    alpha: f32,
    settings: TrimSettings,
    gain: f32,
}

impl Trim {
    pub fn new(sample_rate: u32, settings: TrimSettings) -> Self {
        Self {
            alpha: 1.0 - expf(-1.0 / (SMOOTH_SECONDS * sample_rate as f32)),
            settings,
            gain: 1.0,
        }
    }

    pub fn set(&mut self, settings: TrimSettings) {
        self.settings = settings;
    }
}

impl Effect for Trim {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        let target = self.settings.target_gain;
        let mut gain = self.gain;
        // Settled at unity: the buffer is left alone, bit for bit.
        if channels == 0 || (gain == 1.0 && target == 1.0) {
            return;
        }
        for frame in buf.chunks_exact_mut(channels) {
            gain += (target - gain) * self.alpha;
            if libm::fabsf(target - gain) < SNAP_EPSILON {
                gain = target;
            }
            for sample in frame {
                *sample *= gain;
            }
        }
        self.gain = gain;
    }

    fn reset_state(&mut self) {
        // The knob is a physical position, not signal state.
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_knob_runs_from_silence_through_unity_to_the_maximum() {
        let mut control = TrimControl::new(DEFAULT_MAX_DB);
        let mut gain = |p| control.apply(POSITION_PARAM, p).unwrap().target_gain;
        assert_eq!(gain(-3.0), 0.0);
        assert_eq!(gain(0.25), 0.5);
        assert_eq!(gain(0.5), 1.0);
        assert_eq!(gain(9.0), db_to_gain(12.0) as f32);
        assert_eq!(gain(f64::INFINITY), db_to_gain(12.0) as f32);
    }

    #[test]
    fn auto_gain_is_clamped_and_multiplies_under_the_knob() {
        let mut control = TrimControl::new(DEFAULT_MAX_DB);
        control.apply(POSITION_PARAM, 0.25);
        let settings = control.apply(AUTO_GAIN_PARAM, 100.0).unwrap();
        assert_eq!(settings.target_gain, 0.5 * db_to_gain(24.0) as f32);
        assert_eq!(control.apply(AUTO_GAIN_PARAM, f64::NAN), None);
        assert_eq!(control.apply(POSITION_PARAM, f64::NAN), None);
        assert_eq!(control.apply(7, 1.0), None);
        assert_eq!(control.settings(), settings);
    }

    #[test]
    fn unity_leaves_the_buffer_alone_and_a_turn_lands_on_the_target() {
        let mut trim = Trim::new(48_000, TrimSettings { target_gain: 1.0 });
        let mut buf = [f32::NAN, -0.0];
        trim.process(&mut buf, 2);
        assert!(buf[0].is_nan() && buf[1].is_sign_negative());

        trim.set(TrimSettings { target_gain: 0.0 });
        let mut buf = [1.0; 2 * 8_000];
        trim.process(&mut buf, 2);
        assert!(buf[0] < 1.0 && buf[0] > 0.99);
        assert_eq!(buf[2 * 8_000 - 1], 0.0);
        assert_eq!(trim.gain, 0.0);
    }
}
