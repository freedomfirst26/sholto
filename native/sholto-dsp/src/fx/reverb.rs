//! `Effects/ReverbEffect.cs`: a Freeverb-style room. Per channel, eight parallel damped comb filters feed four series
//! all-passes. Switching it off gates only the input into the combs (over about 5 ms), so the tail rings out; the dry
//! sound always passes.

use crate::{Effect, Samples, SetupError};

use super::smooth::flush_denormal;
use super::tempo::five_ms_gain_alpha;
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
const ALLPASS_GAIN: f32 = 0.5;
/// Frames worked on at a time.
const BLOCK_FRAMES: usize = 64;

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

    /// Each comb's feedback is `10^(-3 len / (RT60 fs))`, so every comb falls 60 dB in the same time.
    pub fn settings(&self) -> ReverbSettings {
        let rt60 = self.decay_seconds();
        let mut comb_feedback = [0.0; MAX_CHANNELS * COMBS];
        let channels = self.channels.clamp(1, MAX_CHANNELS);
        for (channel, combs) in comb_feedback
            .chunks_exact_mut(COMBS)
            .take(channels)
            .enumerate()
        {
            for (feedback, &tuning) in combs.iter_mut().zip(COMB_TUNING.iter()) {
                let len = line_len(tuning, channel, self.sample_rate) as f64;
                let gain =
                    crate::maths::pow(10.0, -3.0 * len / (rt60 * f64::from(self.sample_rate)));
                *feedback = gain as f32;
            }
        }
        ReverbSettings {
            on: self.enabled,
            comb_feedback,
        }
    }

    /// `None` for a parameter that is not the effect's own. A not-a-number length stays one, as `Math.Clamp` leaves it.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<ReverbSettings> {
        match param {
            ENABLED_PARAM => self.enabled = value != 0.0,
            BEATS_PARAM => self.beats = value.clamp(MIN_BEATS, MAX_BEATS),
            _ => return None,
        }
        Some(self.settings())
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
        let seconds = self.beats * 60.0 / self.bpm;
        // Not `f64::clamp`, which panics on bounds that C# lets through (a not-a-number).
        if seconds < self.params.min_seconds {
            self.params.min_seconds
        } else if seconds > self.params.max_seconds {
            self.params.max_seconds
        } else {
            seconds
        }
    }
}

pub struct Reverb<S> {
    channels: usize,
    settings: ReverbSettings,
    memory: S,
    /// Where each comb line starts and how long it is, `[channel * COMBS + comb]`.
    combs: [Line; MAX_CHANNELS * COMBS],
    /// `[channel * ALLPASSES + allpass]`.
    allpasses: [Line; MAX_CHANNELS * ALLPASSES],
    /// Frames of all the lines together; the combs' damping stores follow them.
    lines_len: usize,
    damp: f32,
    wet_gain: f32,
    input_scale: f32,
    gain_alpha: f32,
    input_gain: f32,
}

/// One delay line inside the working memory.
#[derive(Clone, Copy, Default)]
struct Line {
    start: usize,
    len: usize,
    pos: usize,
}

impl Line {
    /// The next `len` slots must not pass the end of the line.
    fn advance_by(&mut self, len: usize) {
        self.pos += len;
        if self.pos >= self.len {
            self.pos = 0;
        }
    }

    /// Runs `signal` through this line as an all-pass, in place.
    fn run_allpass(&mut self, memory: &mut [f32], mut signal: &mut [f32]) {
        while !signal.is_empty() {
            let run = signal.len().min(self.len - self.pos);
            let from = self.start + self.pos;
            let Some(slots) = memory.get_mut(from..from + run) else {
                return;
            };
            let Some((head, tail)) = signal.split_at_mut_checked(run) else {
                return;
            };
            for (slot, sample) in slots.iter_mut().zip(head) {
                let delayed = *slot;
                *slot = *sample + delayed * ALLPASS_GAIN;
                *sample = delayed - *sample;
            }
            self.advance_by(run);
            signal = tail;
        }
    }
}

/// Feeds `input` to one channel's damped combs side by side and adds their outputs to `sums`, the first comb first. Each comb's
/// damping is a chain from frame to frame; side by side the chains overlap in the processor.
#[allow(clippy::too_many_arguments)]
fn run_combs(
    combs: &mut [Line; COMBS],
    stores: &mut [f32; COMBS],
    feedbacks: &[f32; COMBS],
    memory: &mut [f32],
    mut input: &[f32],
    mut sums: &mut [f32],
    damp: f32,
    undamp: f32,
) {
    while !input.is_empty() {
        // Up to the first of the lines to wrap.
        let run = combs
            .iter()
            .fold(input.len(), |run, comb| run.min(comb.len - comb.pos));
        let ranges = combs.map(|comb| comb.start + comb.pos..comb.start + comb.pos + run);
        let Ok([a, b, c, d, e, f, g, h]) = memory.get_disjoint_mut(ranges) else {
            return;
        };
        let Some((now, later)) = input.split_at_checked(run) else {
            return;
        };
        let Some((head, tail)) = sums.split_at_mut_checked(run) else {
            return;
        };
        let slots = a
            .iter_mut()
            .zip(b)
            .zip(c)
            .zip(d)
            .zip(e)
            .zip(f)
            .zip(g)
            .zip(h);
        for ((&x, sum), (((((((a, b), c), d), e), f), g), h)) in now.iter().zip(head).zip(slots) {
            let outs = [*a, *b, *c, *d, *e, *f, *g, *h];
            let mut damped = [0.0_f32; COMBS];
            for ((damped, &out), &store) in damped.iter_mut().zip(&outs).zip(stores.iter()) {
                let v = out * undamp + store * damp;
                *damped = flush_denormal(v);
            }
            let mut back = [0.0_f32; COMBS];
            for ((back, &damped), &feedback) in back.iter_mut().zip(&damped).zip(feedbacks) {
                *back = x + damped * feedback;
            }
            *stores = damped;
            [*a, *b, *c, *d, *e, *f, *g, *h] = back;
            *sum = outs.iter().fold(*sum, |acc, &out| acc + out);
        }
        for comb in combs.iter_mut() {
            comb.advance_by(run);
        }
        input = later;
        sums = tail;
    }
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
        // C#'s `Math.Clamp` of the decay time throws on crossed bounds.
        if channels > MAX_CHANNELS || params.min_seconds > params.max_seconds {
            return Err(SetupError::BadParameter);
        }
        if memory.as_mut().len() < Self::memory_len(sample_rate, channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        let channels = channels.max(1);
        let mut combs = [Line::default(); MAX_CHANNELS * COMBS];
        let mut allpasses = [Line::default(); MAX_CHANNELS * ALLPASSES];
        let mut start = 0;
        let mut place = |line: &mut Line, tuning: usize, channel: usize| {
            let len = line_len(tuning, channel, sample_rate);
            *line = Line { start, len, pos: 0 };
            start += len;
        };
        for (channel, lines) in combs.chunks_exact_mut(COMBS).take(channels).enumerate() {
            for (line, &tuning) in lines.iter_mut().zip(COMB_TUNING.iter()) {
                place(line, tuning, channel);
            }
        }
        for (channel, lines) in allpasses
            .chunks_exact_mut(ALLPASSES)
            .take(channels)
            .enumerate()
        {
            for (line, &tuning) in lines.iter_mut().zip(ALLPASS_TUNING.iter()) {
                place(line, tuning, channel);
            }
        }
        let mut reverb = Self {
            channels,
            settings,
            memory,
            combs,
            allpasses,
            lines_len: start,
            damp: params.damping.clamp(0.0, 1.0) as f32,
            wet_gain: params.wet_gain as f32,
            input_scale: params.input_gain as f32 / channels as f32,
            gain_alpha: five_ms_gain_alpha(sample_rate),
            input_gain: 0.0,
        };
        reverb.reset_state();
        Ok(reverb)
    }

    pub fn set(&mut self, settings: ReverbSettings) {
        self.settings = settings;
    }
}

impl<S: Samples> Effect for Reverb<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        if channels == 0 {
            return;
        }
        let target: f32 = if self.settings.on { 1.0 } else { 0.0 };
        let mut gain = self.input_gain;
        let damp = self.damp;
        let undamp = 1.0 - self.damp;
        let channel_count = channels.min(self.channels);
        let memory = self.memory.as_mut();
        let Some((lines, rest)) = memory.split_at_mut_checked(self.lines_len) else {
            return;
        };
        // A block at a time, so that each delay line is walked over in one go: what one line holds never depends on
        // another, and the combs' outputs are still added in the combs' order.
        for block in buf.chunks_mut(BLOCK_FRAMES * channels) {
            let frames = block.len() / channels;
            let mut input = [0.0_f32; BLOCK_FRAMES];
            for (input, frame) in input.iter_mut().zip(block.chunks_exact(channels)) {
                gain += (target - gain) * self.gain_alpha;
                let mut sum = 0.0_f32;
                for &sample in frame.iter().take(channel_count) {
                    sum += sample;
                }
                *input = sum * self.input_scale * gain;
            }
            let Some(input) = input.get(..frames) else {
                return;
            };

            let banks = self
                .combs
                .chunks_exact_mut(COMBS)
                .zip(self.allpasses.chunks_exact_mut(ALLPASSES))
                .zip(rest.chunks_exact_mut(COMBS))
                .zip(self.settings.comb_feedback.chunks_exact(COMBS))
                .take(channel_count);
            for (channel, (((combs, allpasses), stores), feedbacks)) in banks.enumerate() {
                let mut sums = [0.0_f32; BLOCK_FRAMES];
                let Some(sums) = sums.get_mut(..frames) else {
                    return;
                };
                let (Some(combs), Some(stores), Some(feedbacks)) = (
                    combs.first_chunk_mut::<COMBS>(),
                    stores.first_chunk_mut::<COMBS>(),
                    feedbacks.first_chunk::<COMBS>(),
                ) else {
                    return;
                };
                run_combs(combs, stores, feedbacks, lines, input, sums, damp, undamp);
                for allpass in allpasses.iter_mut() {
                    allpass.run_allpass(lines, sums);
                }

                for (frame, &acc) in block.chunks_exact_mut(channels).zip(sums.iter()) {
                    if let Some(sample) = frame.get_mut(channel) {
                        *sample += acc * self.wet_gain;
                    }
                }
            }
        }
        self.input_gain = gain;
    }

    fn reset_state(&mut self) {
        self.input_gain = 0.0;
        self.memory.as_mut().fill(0.0);
        for line in self.combs.iter_mut().chain(self.allpasses.iter_mut()) {
            line.pos = 0;
        }
    }

    fn skip_at_mix_zero(&self) -> bool {
        false
    }
}
