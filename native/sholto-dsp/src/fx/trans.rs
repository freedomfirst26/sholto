//! `Effects/TransEffect.cs`.

use crate::Effect;

use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "trans";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 1.0 / 16.0;
pub const MAX_BEATS: f64 = 1.0;
pub const DEFAULT_BEATS: f64 = 0.25;

/// Length of a gate edge, so there are no clicks.
const EDGE_RAMP_SECONDS: f64 = 0.003;
/// The gate is open for the first half of each cycle.
const OPEN_FRACTION: f64 = 0.5;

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

    /// `None` for an id that is not this half's. A not-a-number switches on, and as a length means the default,
    /// as in the C#.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<TransSettings> {
        match param {
            ENABLED_PARAM => self.settings.on = value != 0.0,
            BEATS_PARAM => {
                let beats = if value.is_nan() { DEFAULT_BEATS } else { value };
                self.settings.beats = beats.clamp(MIN_BEATS, MAX_BEATS);
            }
            _ => return None,
        }
        Some(self.settings)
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

/// A beat gate: the sound plays for the first half of every cycle and is cut for the second. With a clock the
/// cycles are locked to the grid; without one the gate runs free at the grid's beat period.
pub struct Trans {
    sample_rate: u32,
    settings: TransSettings,
    clock: Option<TransClock>,
    /// The most the gate's gain moves in one frame.
    edge_step: f32,
    gain: f32,
    /// Where the free-running gate has got to, in beats.
    free_beats: f64,
}

impl Trans {
    pub fn new(sample_rate: u32, settings: TransSettings) -> Self {
        Self {
            sample_rate,
            settings,
            clock: None,
            edge_step: (1.0 / (EDGE_RAMP_SECONDS * f64::from(sample_rate)).max(1.0)) as f32,
            gain: 1.0,
            free_beats: 0.0,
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
        if channels == 0 {
            return;
        }
        let on = self.settings.on;
        let frames = buf.len() / channels;
        let grid = self.settings.grid;
        let speed = f64::from(self.clock.map_or(1.0, |clock| clock.speed));
        let beats_per_frame = speed / (f64::from(self.sample_rate) * grid.beat_period_sec);

        let start_beats = match self.clock {
            None => {
                let start = self.free_beats;
                self.free_beats += frames as f64 * beats_per_frame;
                start
            }
            // The playhead is read after the player has consumed the buffer.
            Some(clock) => {
                let start_sec = (clock.position_frames as f64 - frames as f64 * speed)
                    / f64::from(self.sample_rate);
                (start_sec - grid.anchor_sec) / grid.beat_period_sec
            }
        };

        if !on && self.gain >= 1.0 {
            return; // settled open: pass-through
        }

        let length = self.settings.beats;
        let cycle = start_beats / length;
        let mut phase = cycle - libm::floor(cycle);
        let phase_step = beats_per_frame / length;
        let mut gain = self.gain;
        let step = self.edge_step;

        for frame in buf.chunks_exact_mut(channels) {
            let target: f32 = if !on || phase < OPEN_FRACTION {
                1.0
            } else {
                0.0
            };
            let delta = target - gain;
            gain += if delta > step {
                step
            } else if delta < -step {
                -step
            } else {
                delta
            };

            for sample in frame {
                *sample *= gain;
            }

            phase += phase_step;
            if phase >= 1.0 {
                phase -= 1.0;
            } else if phase < 0.0 {
                phase += 1.0;
            }
        }

        self.gain = gain;
    }

    fn reset_state(&mut self) {
        self.gain = 1.0;
        self.free_beats = 0.0;
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
