//! `Effects/ReverbEffect.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Effect, Samples, SetupError};

use super::{DEFAULT_BPM, EffectParam, MIX_PARAM, ParamCurve};

pub const ID: &str = "reverb";
pub const ENABLED_PARAM: u32 = 0;
pub const BEATS_PARAM: u32 = 1;
pub const MIN_BEATS: f64 = 1.0;
pub const MAX_BEATS: f64 = 16.0;
pub const DEFAULT_BEATS: f64 = 4.0;
pub const COMBS: usize = 8;
pub const ALLPASSES: usize = 4;
/// Decks are stereo.
pub const MAX_CHANNELS: usize = 2;
pub const REFERENCE_RATE: f64 = 44100.0;
pub const COMB_TUNING: [usize; COMBS] = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
pub const ALLPASS_TUNING: [usize; ALLPASSES] = [556, 441, 341, 225];
pub const STEREO_SPREAD: usize = 23;

/// The reverb's part of `PadEffectOptions`, with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct ReverbParams {
    pub min_seconds: f64,
    pub max_seconds: f64,
    pub damping: f64,
    pub wet_gain: f64,
    pub input_gain: f64,
}

impl Default for ReverbParams {
    fn default() -> Self {
        Self {
            min_seconds: 0.3,
            max_seconds: 12.0,
            damping: 0.4,
            wet_gain: 0.35,
            input_gain: 0.1,
        }
    }
}

/// Frames of a comb or all-pass line with this tuning on this channel.
pub fn line_len(tuning: usize, channel: usize, sample_rate: u32) -> usize {
    let spread = (channel & 1) * STEREO_SPREAD;
    let scale = f64::from(sample_rate) / REFERENCE_RATE;
    (libm::rint((tuning + spread) as f64 * scale) as usize).max(1)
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
pub struct ReverbSettings {
    pub on: bool,
    /// `[channel * COMBS + comb]`.
    pub comb_feedback: [f32; MAX_CHANNELS * COMBS],
}

#[derive(Clone, Debug)]
pub struct ReverbControl {
    enabled: bool,
    beats: f64,
    bpm: f64,
    sample_rate: u32,
    channels: usize,
    params: ReverbParams,
}

impl ReverbControl {
    pub fn new(sample_rate: u32, channels: usize, params: ReverbParams) -> Self {
        Self {
            enabled: false,
            beats: DEFAULT_BEATS,
            bpm: DEFAULT_BPM,
            sample_rate,
            channels,
            params,
        }
    }

    pub fn settings(&self) -> ReverbSettings {
        // To port: what `OnTimingChanged` computes.
        ReverbSettings {
            on: self.enabled,
            comb_feedback: [0.0; MAX_CHANNELS * COMBS],
        }
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<ReverbSettings> {
        // To port.
        let _ = (param, value);
        None
    }

    /// Zero or less means [`DEFAULT_BPM`].
    pub fn set_tempo(&mut self, bpm: f64) -> ReverbSettings {
        self.bpm = if bpm > 0.0 { bpm } else { DEFAULT_BPM };
        self.settings()
    }

    /// The control half of a reset: the effect is switched off.
    pub fn reset(&mut self) -> ReverbSettings {
        self.enabled = false;
        self.settings()
    }

    /// The tail's length now: the beats at this tempo, held to the params' range.
    pub fn decay_seconds(&self) -> f64 {
        (self.beats * 60.0 / self.bpm)
            .max(self.params.min_seconds)
            .min(self.params.max_seconds)
    }
}

pub struct Reverb<S> {
    sample_rate: u32,
    channels: usize,
    params: ReverbParams,
    settings: ReverbSettings,
    memory: S,
}

impl<S: Samples> Reverb<S> {
    /// Every comb line, then every all-pass line, then the combs' damping stores.
    pub fn memory_len(sample_rate: u32, channels: usize) -> usize {
        let channels = channels.clamp(1, MAX_CHANNELS);
        let lines: usize = (0..channels)
            .flat_map(|ch| {
                COMB_TUNING
                    .iter()
                    .chain(ALLPASS_TUNING.iter())
                    .map(move |&t| line_len(t, ch, sample_rate))
            })
            .sum();
        lines + channels * COMBS
    }

    pub fn new(
        sample_rate: u32,
        channels: usize,
        params: ReverbParams,
        settings: ReverbSettings,
        mut memory: S,
    ) -> Result<Self, SetupError> {
        if channels > MAX_CHANNELS {
            return Err(SetupError::BadParameter);
        }
        if memory.as_mut().len() < Self::memory_len(sample_rate, channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self {
            sample_rate,
            channels,
            params,
            settings,
            memory,
        })
    }

    pub fn set(&mut self, settings: ReverbSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Reverb<S> {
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
