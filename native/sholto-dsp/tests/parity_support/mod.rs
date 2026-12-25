//! Shared by the `parity_*` tests: the Rust twin of the C# tests' signals, and one deck effect (control half, sound half
//! and output stage) driven the way a C# `DeckEffect` is.
#![allow(dead_code, clippy::large_enum_variant)]

use sholto_dsp::Effect;
use sholto_dsp::fx::color_filter::{self, ColorFilter, ColorFilterControl};
use sholto_dsp::fx::crush::{self, Crush, CrushControl};
use sholto_dsp::fx::echo::{self, Echo, EchoControl};
use sholto_dsp::fx::eq::{self, Eq, EqControl};
use sholto_dsp::fx::flanger::{self, Flanger, FlangerControl, FlangerParams};
use sholto_dsp::fx::reverb::{self, Reverb, ReverbControl, ReverbParams};
use sholto_dsp::fx::roll::{self, Roll, RollControl};
use sholto_dsp::fx::stage::OutputStage;
use sholto_dsp::fx::sweep::{self, Sweep, SweepControl, SweepParams};
use sholto_dsp::fx::trans::{self, Trans, TransControl};
use sholto_dsp::fx::trim::{self, Trim, TrimControl};
use sholto_dsp::fx::{EffectKind, EffectParam, MIX_PARAM_ID};

pub const RATE: u32 = 48_000;
pub const SR: usize = 48_000;
/// The block `TestSignals.Run` uses when a C# test names none.
pub const BLOCK: usize = 512;
/// `EffectDriveOptions.InputReference`'s default.
pub const DEFAULT_REFERENCE: f32 = std::f64::consts::FRAC_1_SQRT_2 as f32;

/// `System.Random` built from a seed (the subtractive generator .NET keeps for seeded instances).
pub struct DotNetRandom {
    seeds: [i32; 56],
    next: usize,
    next_p: usize,
}

impl DotNetRandom {
    pub fn new(seed: i32) -> Self {
        let subtraction = seed.checked_abs().unwrap_or(i32::MAX);
        let mut seeds = [0_i32; 56];
        let mut mj = 161_803_398_i32.wrapping_sub(subtraction);
        seeds[55] = mj;
        let mut mk = 1_i32;
        let mut ii = 0;
        for _ in 1..55 {
            ii += 21;
            if ii >= 55 {
                ii -= 55;
            }
            seeds[ii] = mk;
            mk = mj.wrapping_sub(mk);
            if mk < 0 {
                mk = mk.wrapping_add(i32::MAX);
            }
            mj = seeds[ii];
        }
        for _ in 1..5 {
            for i in 1..56 {
                let mut n = i + 30;
                if n >= 55 {
                    n -= 55;
                }
                seeds[i] = seeds[i].wrapping_sub(seeds[1 + n]);
                if seeds[i] < 0 {
                    seeds[i] = seeds[i].wrapping_add(i32::MAX);
                }
            }
        }
        Self {
            seeds,
            next: 0,
            next_p: 21,
        }
    }

    pub fn next_double(&mut self) -> f64 {
        self.next = if self.next >= 55 { 1 } else { self.next + 1 };
        self.next_p = if self.next_p >= 55 {
            1
        } else {
            self.next_p + 1
        };
        let mut value = self.seeds[self.next].wrapping_sub(self.seeds[self.next_p]);
        if value == i32::MAX {
            value -= 1;
        }
        if value < 0 {
            value = value.wrapping_add(i32::MAX);
        }
        self.seeds[self.next] = value;
        f64::from(value) * (1.0 / f64::from(i32::MAX))
    }
}

/// `TestSignals.NoiseFrames`: stereo noise, a separate value for every sample.
pub fn noise_frames(frames: usize, seed: i32, amplitude: f32) -> Vec<f32> {
    let mut rng = DotNetRandom::new(seed);
    (0..frames * 2)
        .map(|_| ((rng.next_double() * 2.0 - 1.0) * f64::from(amplitude)) as f32)
        .collect()
}

pub fn frames(seconds: f64) -> usize {
    (seconds * f64::from(RATE)).round_ties_even() as usize
}

pub fn noise(seconds: f64, seed: i32) -> Vec<f32> {
    noise_frames(frames(seconds), seed, 0.3)
}

pub fn silence(seconds: f64) -> Vec<f32> {
    vec![0.0; frames(seconds) * 2]
}

/// `TestSignals.Sine`: amplitude 0.5, computed in double.
pub fn sine(seconds: f64, hz: f64) -> Vec<f32> {
    (0..frames(seconds))
        .flat_map(|i| {
            let v = (0.5 * (std::f64::consts::TAU * hz * i as f64 / f64::from(RATE)).sin()) as f32;
            [v, v]
        })
        .collect()
}

/// The effect tests' `Tone`: 440 Hz at 0.5, computed in single as `MathF.Sin` is.
pub fn tone(frame: usize) -> f32 {
    0.5 * (2.0 * std::f32::consts::PI * 440.0 * frame as f32 / RATE as f32).sin()
}

pub fn quiet(_frame: usize) -> f32 {
    0.0
}

/// The same value on both channels of `count` frames from `start`.
pub fn stereo(count: usize, start: usize, source: impl Fn(usize) -> f32) -> Vec<f32> {
    (0..count)
        .flat_map(|i| {
            let v = source(start + i);
            [v, v]
        })
        .collect()
}

pub fn left(interleaved: &[f32]) -> Vec<f32> {
    interleaved.chunks_exact(2).map(|f| f[0]).collect()
}

pub fn rms(mono: &[f32], from: usize, length: usize) -> f64 {
    let end = mono.len().min(from + length);
    let mut sum = 0.0;
    for &v in &mono[from..end] {
        sum += f64::from(v) * f64::from(v);
    }
    (sum / (end - from).max(1) as f64).sqrt()
}

pub fn max_abs(x: &[f32]) -> f32 {
    x.iter().fold(0.0, |m, v| m.max(v.abs()))
}

pub fn max_diff(a: &[f32], b: &[f32]) -> f32 {
    assert_eq!(a.len(), b.len());
    a.iter().zip(b).fold(0.0, |m, (x, y)| m.max((x - y).abs()))
}

/// Largest change between neighbouring frames of either channel.
pub fn max_step(interleaved: &[f32]) -> f32 {
    interleaved
        .iter()
        .zip(interleaved.iter().skip(2))
        .fold(0.0, |m, (a, b)| m.max((b - a).abs()))
}

/// xUnit's `Assert.Equal(expected, actual, places)`: equal once both are rounded to that many places.
#[track_caller]
pub fn assert_places(expected: f64, actual: f64, places: i32) {
    let scale = 10_f64.powi(places);
    assert_eq!(
        (expected * scale).round_ties_even(),
        (actual * scale).round_ties_even(),
        "expected {expected}, got {actual} ({places} places)"
    );
}

/// 64-bit FNV-1a over the bits of a stream of floats, low byte first.
pub struct Fnv(pub u64);

impl Default for Fnv {
    fn default() -> Self {
        Self(14_695_981_039_346_656_037)
    }
}

impl Fnv {
    pub fn add(&mut self, samples: &[f32]) {
        for sample in samples {
            for byte in sample.to_bits().to_le_bytes() {
                self.0 = (self.0 ^ u64::from(byte)).wrapping_mul(1_099_511_628_211);
            }
        }
    }
}

pub enum Unit {
    Trim(TrimControl, Trim),
    Eq(EqControl, Eq<Vec<f32>>),
    Echo(EchoControl, Echo<Vec<f32>>),
    Roll(RollControl, Roll<Vec<f32>>),
    Crush(CrushControl, Crush<Vec<f32>>),
    Trans(TransControl, Trans),
    Reverb(ReverbControl, Reverb<Vec<f32>>),
    Flanger(FlangerControl, Flanger<Vec<f32>>),
    Sweep(SweepControl, Sweep<Vec<f32>>),
    Filter(ColorFilterControl, ColorFilter<Vec<f32>>),
}

/// One stereo deck effect at 48 kHz.
pub struct Fx {
    pub unit: Unit,
    pub stage: OutputStage<Vec<f32>>,
}

macro_rules! order {
    ($control:ident, $sound:ident, $id:ident, $value:ident) => {
        if let Some(settings) = $control.apply($id, $value) {
            $sound.set(settings);
        }
    };
}

impl Fx {
    /// As the C# effect factory builds it.
    pub fn new(id: &str) -> Self {
        Self::with_drive(id, DEFAULT_REFERENCE)
    }

    pub fn with_drive(id: &str, reference: f32) -> Self {
        let unit = match id {
            trim::ID => {
                let control = TrimControl::new(trim::DEFAULT_MAX_DB);
                let sound = Trim::new(RATE, control.settings());
                Unit::Trim(control, sound)
            }
            eq::ID => {
                let control = EqControl::default();
                let memory = vec![0.0; Eq::<Vec<f32>>::state_len(2)];
                let sound = Eq::new(RATE, 2, control.settings(), memory).unwrap();
                Unit::Eq(control, sound)
            }
            echo::ID => {
                let control = EchoControl::new(RATE);
                let memory = vec![0.0; Echo::<Vec<f32>>::memory_len(RATE, 2)];
                let sound = Echo::new(RATE, 2, control.settings(), memory).unwrap();
                Unit::Echo(control, sound)
            }
            roll::ID => {
                let control = RollControl::new(RATE);
                let memory = vec![0.0; Roll::<Vec<f32>>::memory_len(RATE, 2)];
                let sound = Roll::new(RATE, 2, control.settings(), memory).unwrap();
                Unit::Roll(control, sound)
            }
            crush::ID => {
                let control = CrushControl::default();
                let memory = vec![0.0; Crush::<Vec<f32>>::held_len(2)];
                let sound = Crush::new(RATE, 2, reference, control.settings(), memory).unwrap();
                Unit::Crush(control, sound)
            }
            trans::ID => {
                let control = TransControl::default();
                let sound = Trans::new(RATE, control.settings());
                Unit::Trans(control, sound)
            }
            reverb::ID => {
                let params = ReverbParams::default();
                let control = ReverbControl::new(RATE, 2, params);
                let memory = vec![0.0; Reverb::<Vec<f32>>::memory_len(RATE, 2)];
                let sound = Reverb::new(RATE, 2, params, control.settings(), memory).unwrap();
                Unit::Reverb(control, sound)
            }
            flanger::ID => {
                let params = FlangerParams::default();
                let control = FlangerControl::new(RATE);
                let memory = vec![0.0; Flanger::<Vec<f32>>::memory_len(RATE, 2, &params)];
                let sound = Flanger::new(RATE, 2, params, control.settings(), memory).unwrap();
                Unit::Flanger(control, sound)
            }
            sweep::ID => {
                let control = SweepControl::new(RATE);
                let memory = vec![0.0; Sweep::<Vec<f32>>::memory_len(2)];
                let sound = Sweep::new(RATE, 2, SweepParams::default(), control.settings(), memory)
                    .unwrap();
                Unit::Sweep(control, sound)
            }
            color_filter::ID => {
                let control = ColorFilterControl::new(RATE);
                let memory = vec![0.0; ColorFilter::<Vec<f32>>::state_len(2)];
                let sound = ColorFilter::new(2, reference, control.settings(), memory).unwrap();
                Unit::Filter(control, sound)
            }
            other => panic!("unknown effect {other}"),
        };
        let dry = vec![0.0; OutputStage::<Vec<f32>>::scratch_len(2)];
        Self {
            unit,
            stage: OutputStage::new(RATE, 2, dry).unwrap(),
        }
    }

    /// The deck chain in order, COLOR filter last.
    pub fn deck_chain() -> Vec<Self> {
        EffectKind::CHAIN
            .iter()
            .map(|kind| Self::new(kind.id()))
            .collect()
    }

    pub fn params(id: &str) -> &'static [EffectParam] {
        EffectKind::CHAIN
            .iter()
            .find(|kind| kind.id() == id)
            .unwrap()
            .params()
    }

    pub fn set(&mut self, id: u32, value: f64) {
        if id == MIX_PARAM_ID {
            self.stage.set_mix(value);
            return;
        }
        match &mut self.unit {
            Unit::Trim(c, s) => order!(c, s, id, value),
            Unit::Eq(c, s) => order!(c, s, id, value),
            Unit::Echo(c, s) => order!(c, s, id, value),
            Unit::Roll(c, s) => order!(c, s, id, value),
            Unit::Crush(c, s) => order!(c, s, id, value),
            Unit::Trans(c, s) => order!(c, s, id, value),
            Unit::Reverb(c, s) => order!(c, s, id, value),
            Unit::Flanger(c, s) => order!(c, s, id, value),
            Unit::Sweep(c, s) => order!(c, s, id, value),
            Unit::Filter(c, s) => order!(c, s, id, value),
        }
    }

    /// Only the tempo-synced effects listen, as in the C#.
    pub fn set_tempo(&mut self, bpm: f64) {
        match &mut self.unit {
            Unit::Echo(c, s) => s.set(c.set_tempo(bpm)),
            Unit::Roll(c, s) => s.set(c.set_tempo(bpm)),
            Unit::Reverb(c, s) => s.set(c.set_tempo(bpm)),
            Unit::Flanger(c, s) => s.set(c.set_tempo(bpm)),
            Unit::Sweep(c, s) => s.set(c.set_tempo(bpm)),
            _ => {}
        }
    }

    /// `DeckEffect.RequestReset`: the control half switches off, then the stage fades and clears.
    pub fn request_reset(&mut self) {
        match &mut self.unit {
            Unit::Echo(c, s) => s.set(c.reset()),
            Unit::Roll(c, s) => s.set(c.reset()),
            Unit::Crush(c, s) => s.set(c.reset()),
            Unit::Trans(c, s) => s.set(c.reset()),
            Unit::Reverb(c, s) => s.set(c.reset()),
            Unit::Flanger(c, s) => s.set(c.reset()),
            Unit::Sweep(c, s) => s.set(c.reset()),
            Unit::Trim(..) | Unit::Eq(..) | Unit::Filter(..) => {}
        }
        self.stage.request_reset();
    }

    pub fn process(&mut self, buf: &mut [f32]) {
        let dsp: &mut dyn Effect = match &mut self.unit {
            Unit::Trim(_, s) => s,
            Unit::Eq(_, s) => s,
            Unit::Echo(_, s) => s,
            Unit::Roll(_, s) => s,
            Unit::Crush(_, s) => s,
            Unit::Trans(_, s) => s,
            Unit::Reverb(_, s) => s,
            Unit::Flanger(_, s) => s,
            Unit::Sweep(_, s) => s,
            Unit::Filter(_, s) => s,
        };
        self.stage.process(buf, 2, dsp);
    }

    /// `TestSignals.Run`: the input through the effect in blocks of `block` frames.
    pub fn run(&mut self, input: &[f32], block: usize) -> Vec<f32> {
        let mut out = input.to_vec();
        for chunk in out.chunks_mut(block * 2) {
            self.process(chunk);
        }
        out
    }

    /// The effect tests' `Run`: `count` frames of `source` from the cursor, which moves on.
    pub fn feed(
        &mut self,
        count: usize,
        source: impl Fn(usize) -> f32,
        cursor: &mut usize,
        block: usize,
    ) -> Vec<f32> {
        feed_chain(std::slice::from_mut(self), count, source, cursor, block)
    }
}

pub fn feed_chain(
    chain: &mut [Fx],
    count: usize,
    source: impl Fn(usize) -> f32,
    cursor: &mut usize,
    block: usize,
) -> Vec<f32> {
    let mut out = stereo(count, *cursor, source);
    for chunk in out.chunks_mut(block * 2) {
        for fx in chain.iter_mut() {
            fx.process(chunk);
        }
    }
    *cursor += count;
    out
}
