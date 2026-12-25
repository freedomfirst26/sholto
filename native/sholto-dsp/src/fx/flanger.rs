//! `Effects/FlangerEffect.cs`: a short feedback delay whose length a triangle LFO sweeps. One cycle starts again from
//! the shortest delay each time the flanger is switched on. Switching ramps between dry and flanged over 5 ms; once
//! fully off, the output is exactly the input and the delay line is left alone.

use crate::maths::{maxf, minf};
use crate::{Effect, Samples, SetupError};

use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "flanger";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 1.0;
pub const MAX_BEATS: f64 = 32.0;
pub const DEFAULT_BEATS: f64 = 16.0;
/// Room past the longest delay for the interpolated read.
pub const GUARD_FRAMES: usize = 4;
/// Declick guard, not a tunable (the output stage's 5 ms ramp).
const RAMP_SECONDS: f64 = 0.005;
const MAX_FEEDBACK: f64 = 0.95;

/// The flanger's part of `PadEffectOptions`, with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct FlangerParams {
    pub min_delay_ms: f64,
    pub max_delay_ms: f64,
    pub feedback: f64,
}

impl Default for FlangerParams {
    fn default() -> Self {
        Self {
            min_delay_ms: 0.3,
            max_delay_ms: 4.0,
            feedback: 0.5,
        }
    }
}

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
pub struct FlangerSettings {
    pub on: bool,
    /// LFO cycles per frame.
    pub phase_step: f64,
}

#[derive(Clone, Debug)]
pub struct FlangerControl {
    enabled: bool,
    beats: f64,
    bpm: f64,
    sample_rate: u32,
}

impl FlangerControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            enabled: false,
            beats: DEFAULT_BEATS,
            bpm: DEFAULT_BPM,
            sample_rate,
        }
    }

    pub fn settings(&self) -> FlangerSettings {
        let period_seconds = self.beats * 60.0 / self.bpm;
        FlangerSettings {
            on: self.enabled,
            phase_step: 1.0 / (period_seconds * f64::from(self.sample_rate)),
        }
    }

    /// `None` for a parameter that is not the effect's own. A not-a-number length stays one, as `Math.Clamp` leaves it.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<FlangerSettings> {
        match param {
            ENABLED_PARAM => self.enabled = value != 0.0,
            BEATS_PARAM => self.beats = value.clamp(MIN_BEATS, MAX_BEATS),
            _ => return None,
        }
        Some(self.settings())
    }

    /// Zero or less means [`DEFAULT_BPM`].
    pub fn set_tempo(&mut self, bpm: f64) -> FlangerSettings {
        self.bpm = if bpm > 0.0 { bpm } else { DEFAULT_BPM };
        self.settings()
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> FlangerSettings {
        self.enabled = false;
        self.settings()
    }
}

pub struct Flanger<S> {
    channels: usize,
    settings: FlangerSettings,
    /// One line of `capacity` frames per channel.
    memory: S,
    capacity: usize,
    /// Frames.
    min_delay: f32,
    /// Frames.
    delay_span: f32,
    feedback: f32,
    ramp_step: f32,
    write_pos: usize,
    phase: f64,
    wet: f32,
    was_on: bool,
}

impl<S: Samples> Flanger<S> {
    /// Frames of one channel's line.
    pub fn capacity_frames(sample_rate: u32, params: &FlangerParams) -> usize {
        let longest = params.max_delay_ms.max(params.min_delay_ms);
        let max_delay = (longest * 0.001 * f64::from(sample_rate)) as f32;
        libm::ceil(f64::from(max_delay)) as usize + GUARD_FRAMES
    }

    pub fn memory_len(sample_rate: u32, channels: usize, params: &FlangerParams) -> usize {
        Self::capacity_frames(sample_rate, params) * channels.max(1)
    }

    pub fn new(
        sample_rate: u32,
        channels: usize,
        params: FlangerParams,
        settings: FlangerSettings,
        mut memory: S,
    ) -> Result<Self, SetupError> {
        // A negative shortest delay would read outside the line (C# would throw while processing).
        if params.min_delay_ms < 0.0 {
            return Err(SetupError::BadParameter);
        }
        if memory.as_mut().len() < Self::memory_len(sample_rate, channels, &params) {
            return Err(SetupError::MemoryTooSmall);
        }
        let min_delay = (params.min_delay_ms * 0.001 * f64::from(sample_rate)) as f32;
        let longest = params.max_delay_ms.max(params.min_delay_ms);
        let max_delay = (longest * 0.001 * f64::from(sample_rate)) as f32;
        let ramp_frames = (libm::rint(RAMP_SECONDS * f64::from(sample_rate)) as i32).max(1);
        let mut flanger = Self {
            channels: channels.max(1),
            settings,
            memory,
            capacity: Self::capacity_frames(sample_rate, &params),
            min_delay,
            delay_span: max_delay - min_delay,
            feedback: params.feedback.clamp(0.0, MAX_FEEDBACK) as f32,
            ramp_step: 1.0 / ramp_frames as f32,
            write_pos: 0,
            phase: 0.0,
            wet: 0.0,
            was_on: false,
        };
        flanger.reset_state();
        Ok(flanger)
    }

    pub fn set(&mut self, settings: FlangerSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Flanger<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        let on = self.settings.on;
        if on && !self.was_on && self.wet == 0.0 {
            self.memory.as_mut().fill(0.0);
            self.phase = 0.0;
        }
        self.was_on = on;
        if (!on && self.wet == 0.0) || channels == 0 {
            return;
        }

        let step = self.settings.phase_step;
        let target: f32 = if on { 1.0 } else { 0.0 };
        let mut wet = self.wet;
        let mut phase = self.phase;
        let mut write_pos = self.write_pos;
        let capacity = self.capacity;
        let memory = self.memory.as_mut();
        for frame in buf.chunks_exact_mut(channels) {
            if wet < target {
                wet = minf(target, wet + self.ramp_step);
            } else if wet > target {
                wet = maxf(target, wet - self.ramp_step);
            }

            let triangle = if phase < 0.5 {
                (2.0 * phase) as f32
            } else {
                (2.0 - 2.0 * phase) as f32
            };
            let delay = self.min_delay + self.delay_span * triangle;
            let mut read_pos = write_pos as f32 - delay;
            if read_pos < 0.0 {
                read_pos += capacity as f32;
                if read_pos >= capacity as f32 {
                    read_pos = 0.0; // A hair below 0 rounds up to capacity in f32.
                }
            }
            let i0 = read_pos as usize;
            let frac = read_pos - i0 as f32;
            let i1 = if i0 + 1 == capacity { 0 } else { i0 + 1 };

            for (line, sample) in memory
                .chunks_exact_mut(capacity)
                .take(self.channels)
                .zip(frame.iter_mut())
            {
                let x = *sample;
                let (Some(&s0), Some(&s1)) = (line.get(i0), line.get(i1)) else {
                    continue;
                };
                let delayed = s0 + (s1 - s0) * frac;
                if let Some(slot) = line.get_mut(write_pos) {
                    *slot = x + delayed * self.feedback;
                }
                let flanged = 0.5 * x + 0.5 * delayed;
                *sample = x + (flanged - x) * wet;
            }

            write_pos += 1;
            if write_pos == capacity {
                write_pos = 0;
            }
            phase += step;
            if phase >= 1.0 {
                phase -= 1.0;
            }
        }
        self.wet = wet;
        self.phase = phase;
        self.write_pos = write_pos;
    }

    fn reset_state(&mut self) {
        self.memory.as_mut().fill(0.0);
        self.write_pos = 0;
        self.phase = 0.0;
        self.wet = 0.0;
        self.was_on = false;
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
