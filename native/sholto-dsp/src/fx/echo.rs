//! `Effects/EchoEffect.cs`.

use crate::{Effect, Samples, SetupError};

use super::smooth::{flush_denormal, smooth_toward};
use super::tempo::{beats_to_samples, five_ms_gain_alpha};
use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "echo";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 0.125;
pub const MAX_BEATS: f64 = 4.0;
pub const DEFAULT_BEATS: f64 = 0.5;

/// The character of the delay; not adjustable.
const FEEDBACK: f32 = 0.55;
const WET: f32 = 0.5;
const DRY: f32 = 1.0;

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
pub struct EchoSettings {
    pub on: bool,
    pub delay_samples: usize,
}

#[derive(Clone, Debug)]
pub struct EchoControl {
    enabled: bool,
    beats: f64,
    bpm: f64,
    sample_rate: u32,
}

impl EchoControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            enabled: false,
            beats: DEFAULT_BEATS,
            bpm: DEFAULT_BPM,
            sample_rate,
        }
    }

    pub fn settings(&self) -> EchoSettings {
        EchoSettings {
            on: self.enabled,
            delay_samples: beats_to_samples(
                self.beats,
                self.bpm,
                self.sample_rate,
                capacity_frames(self.sample_rate),
            ),
        }
    }

    /// `None` for an id that is not this half's. A not-a-number switches on, and as a length gives one frame,
    /// as in the C#.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<EchoSettings> {
        match param {
            ENABLED_PARAM => self.enabled = value != 0.0,
            BEATS_PARAM => self.beats = value.clamp(MIN_BEATS, MAX_BEATS),
            _ => return None,
        }
        Some(self.settings())
    }

    /// Zero or less means [`DEFAULT_BPM`].
    pub fn set_tempo(&mut self, bpm: f64) -> EchoSettings {
        self.bpm = if bpm > 0.0 { bpm } else { DEFAULT_BPM };
        self.settings()
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> EchoSettings {
        self.enabled = false;
        self.settings()
    }
}

/// A feedback delay line per channel, its time locked to the tempo. Switched off it takes no new input but the
/// tail keeps ringing. A change of length moves the read position at once; the jumps are small enough in practice.
pub struct Echo<S> {
    sample_rate: u32,
    channels: usize,
    settings: EchoSettings,
    /// One line of [`Echo::capacity_frames`] per channel, one after the other.
    memory: S,
    /// Shared by every channel's line.
    write_pos: usize,
    /// The on/off switch, ramped over about 5 ms.
    input_gain: f32,
    gain_alpha: f32,
}

impl<S: Samples> Echo<S> {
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
        settings: EchoSettings,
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
            write_pos: 0,
            input_gain: 0.0,
            gain_alpha: five_ms_gain_alpha(sample_rate),
        })
    }

    pub fn set(&mut self, settings: EchoSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Echo<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        let capacity = capacity_frames(self.sample_rate);
        if channels == 0 || capacity == 0 {
            return;
        }
        // The control half already holds the delay to this range.
        let delay = self.settings.delay_samples.min(capacity - 1).max(1);
        let target_gain = if self.settings.on { 1.0 } else { 0.0 };
        let line_count = self.channels.max(1);
        let mut gain = self.input_gain;
        let mut write_pos = self.write_pos;
        let memory = self.memory.as_mut();

        for frame in buf.chunks_exact_mut(channels) {
            gain = smooth_toward(gain, target_gain, self.gain_alpha);

            let read_pos = if write_pos >= delay {
                write_pos - delay
            } else {
                write_pos + capacity - delay
            };

            let lines = memory.chunks_exact_mut(capacity).take(line_count);
            for (line, sample) in lines.zip(frame.iter_mut()) {
                let input = *sample;
                let delayed = line.get(read_pos).copied().unwrap_or(0.0);

                // The feedback runs whether on or not: that is the tail. Only new input is gated.
                if let Some(slot) = line.get_mut(write_pos) {
                    *slot = flush_denormal(input * gain + delayed * FEEDBACK);
                }
                *sample = input * DRY + delayed * WET;
            }

            write_pos += 1;
            if write_pos >= capacity {
                write_pos = 0;
            }
        }

        self.write_pos = write_pos;
        self.input_gain = gain;
    }

    fn reset_state(&mut self) {
        self.input_gain = 0.0;
        self.write_pos = 0;
        self.memory.as_mut().fill(0.0);
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
