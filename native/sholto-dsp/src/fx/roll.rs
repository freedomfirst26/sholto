//! `Effects/BeatRepeatEffect.cs`.

use crate::{Effect, Samples, SetupError};

use super::smooth::smooth_toward;
use super::tempo::{beats_to_samples, five_ms_gain_alpha};
use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "roll";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 0.0625;
pub const MAX_BEATS: f64 = 4.0;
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

/// `(int)(sampleRate * CapacitySeconds)` with 4 s.
fn capacity_frames(sample_rate: u32) -> usize {
    sample_rate as usize * 4
}

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct RollSettings {
    pub on: bool,
    pub period_samples: usize,
}

#[derive(Clone, Debug)]
pub struct RollControl {
    enabled: bool,
    beats: f64,
    bpm: f64,
    sample_rate: u32,
}

impl RollControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            enabled: false,
            beats: DEFAULT_BEATS,
            bpm: DEFAULT_BPM,
            sample_rate,
        }
    }

    pub fn settings(&self) -> RollSettings {
        RollSettings {
            on: self.enabled,
            period_samples: beats_to_samples(
                self.beats,
                self.bpm,
                self.sample_rate,
                capacity_frames(self.sample_rate),
            ),
        }
    }

    /// `None` for an id that is not this half's. A not-a-number switches on, and as a length gives one frame,
    /// as in the C#.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<RollSettings> {
        match param {
            ENABLED_PARAM => self.enabled = value != 0.0,
            BEATS_PARAM => self.beats = value.clamp(MIN_BEATS, MAX_BEATS),
            _ => return None,
        }
        Some(self.settings())
    }

    /// Zero or less means [`DEFAULT_BPM`].
    pub fn set_tempo(&mut self, bpm: f64) -> RollSettings {
        self.bpm = if bpm > 0.0 { bpm } else { DEFAULT_BPM };
        self.settings()
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> RollSettings {
        self.enabled = false;
        self.settings()
    }
}

/// Beat repeat: captures a beat-length slice on its first pass and loops it while held. The deck underneath keeps
/// playing, so fading back to the input on release is already where the track would have been.
pub struct Roll<S> {
    sample_rate: u32,
    channels: usize,
    settings: RollSettings,
    /// One capture line of [`Roll::capacity_frames`] per channel, one after the other.
    memory: S,
    /// The on/off switch ramped over about 5 ms; also the crossfade from the input to the repeat.
    repeat_gain: f32,
    gain_alpha: f32,
    was_enabled: bool,
    /// The length of the running hold.
    active_period: usize,
    phase: usize,
    capturing: bool,
}

impl<S: Samples> Roll<S> {
    /// Frames of one channel's line: 4 s.
    pub fn capacity_frames(sample_rate: u32) -> usize {
        capacity_frames(sample_rate)
    }

    pub fn memory_len(sample_rate: u32, channels: usize) -> usize {
        Self::capacity_frames(sample_rate) * channels.max(1)
    }

    pub fn new(
        sample_rate: u32,
        channels: usize,
        settings: RollSettings,
        mut memory: S,
    ) -> Result<Self, SetupError> {
        if memory.as_mut().len() < Self::memory_len(sample_rate, channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        memory.as_mut().fill(0.0);
        Ok(Self {
            sample_rate,
            channels,
            settings,
            memory,
            repeat_gain: 0.0,
            gain_alpha: five_ms_gain_alpha(sample_rate),
            was_enabled: false,
            active_period: 1,
            phase: 0,
            capturing: false,
        })
    }

    pub fn set(&mut self, settings: RollSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Roll<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        let capacity = capacity_frames(self.sample_rate);
        if channels == 0 || capacity == 0 {
            return;
        }
        let on = self.settings.on;
        let target_gain = if on { 1.0 } else { 0.0 };
        let period = self.settings.period_samples.min(capacity - 1).max(1);
        let line_count = self.channels.max(1);
        let mut gain = self.repeat_gain;
        let mut active_period = self.active_period;
        let mut phase = self.phase;
        let mut capturing = self.capturing;
        let mut was_enabled = self.was_enabled;
        let memory = self.memory.as_mut();

        for frame in buf.chunks_exact_mut(channels) {
            // A press starts a fresh capture; so does a change of length while held (the BEAT arrows).
            if on && (!was_enabled || period != active_period) {
                active_period = period;
                phase = 0;
                capturing = true;
            }
            was_enabled = on;

            gain = smooth_toward(gain, target_gain, self.gain_alpha);

            let lines = memory.chunks_exact_mut(capacity).take(line_count);
            for (line, sample) in lines.zip(frame.iter_mut()) {
                let input = *sample;
                let repeated = match line.get_mut(phase) {
                    Some(slot) => {
                        if capturing {
                            *slot = input;
                        }
                        *slot
                    }
                    None => input,
                };

                *sample = input * (1.0 - gain) + repeated * gain;
            }

            phase += 1;
            if phase >= active_period {
                phase = 0;
                capturing = false;
            }
        }

        self.repeat_gain = gain;
        self.active_period = active_period;
        self.phase = phase;
        self.capturing = capturing;
        self.was_enabled = was_enabled;
    }

    fn reset_state(&mut self) {
        self.repeat_gain = 0.0;
        self.was_enabled = false;
        self.phase = 0;
        self.capturing = false;
        self.active_period = 1;
        self.memory.as_mut().fill(0.0);
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
