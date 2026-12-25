//! `Effects/TransEffect.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::Effect;

use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "trans";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 1.0 / 16.0;
pub const MAX_BEATS: f64 = 1.0;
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

/// The beat grid the gate is locked to.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Grid {
    pub anchor_sec: f64,
    pub beat_period_sec: f64,
}

pub const DEFAULT_GRID: Grid = Grid {
    anchor_sec: 0.0,
    beat_period_sec: 60.0 / DEFAULT_BPM,
};

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct TransSettings {
    pub on: bool,
    pub beats: f64,
    pub grid: Grid,
}

/// Where the deck is: the playhead in frames after the buffer being processed, and its speed.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct TransClock {
    pub position_frames: i64,
    pub speed: f32,
}

#[derive(Clone, Debug)]
pub struct TransControl {
    settings: TransSettings,
}

impl Default for TransControl {
    fn default() -> Self {
        Self {
            settings: TransSettings {
                on: false,
                beats: DEFAULT_BEATS,
                grid: DEFAULT_GRID,
            },
        }
    }
}

impl TransControl {
    pub fn settings(&self) -> TransSettings {
        self.settings
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<TransSettings> {
        // To port.
        let _ = (param, value);
        None
    }

    /// No anchor, or no period, means [`DEFAULT_GRID`].
    pub fn set_grid(&mut self, anchor_sec: Option<f64>, beat_period_sec: f64) -> TransSettings {
        self.settings.grid = match anchor_sec {
            Some(anchor_sec) if beat_period_sec > 0.0 => Grid {
                anchor_sec,
                beat_period_sec,
            },
            _ => DEFAULT_GRID,
        };
        self.settings
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> TransSettings {
        self.settings.on = false;
        self.settings
    }
}

pub struct Trans {
    sample_rate: u32,
    settings: TransSettings,
    clock: Option<TransClock>,
}

impl Trans {
    pub fn new(sample_rate: u32, settings: TransSettings) -> Self {
        Self {
            sample_rate,
            settings,
            clock: None,
        }
    }

    pub fn set(&mut self, settings: TransSettings) {
        self.settings = settings;
    }

    /// Set before each `process`. `None`: the gate runs free.
    pub fn set_clock(&mut self, clock: Option<TransClock>) {
        self.clock = clock;
    }
}

impl Effect for Trans {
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
