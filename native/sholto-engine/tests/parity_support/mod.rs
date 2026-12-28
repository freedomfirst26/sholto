//! What the engine-level twins of the C# tests share, on top of `engine_support`. Every test file that uses this
//! declares `mod engine_support;` too.

#![allow(dead_code)]

use sholto_engine::abi::*;

use crate::engine_support::{Engine, leak};

pub const RATE: usize = 48_000;

/// `TransparentStaging`: no headroom gain, no look-ahead and a ceiling the test signals never reach, so a deck's
/// samples come out as they are. (The C# ceiling is 60 dB; `sh_engine_create` takes at most 24.)
pub fn transparent() -> sh_engine_config {
    sh_engine_config {
        headroom_gain: 1.0,
        limiter_lookahead_ms: 0.0,
        limiter_ceiling_db: 24.0,
        ..Default::default()
    }
}

/// A sine with the same value on both channels.
pub fn sine(frames: usize, hz: f64, amplitude: f64) -> &'static [f32] {
    leak(
        (0..frames)
            .flat_map(|n| {
                let phase = std::f64::consts::TAU * hz * n as f64 / RATE as f64;
                [(amplitude * phase.sin()) as f32; 2]
            })
            .collect(),
    )
}

/// `HandoverFeedTests.Ramp`: `samples` interleaved samples that tell their own index.
pub fn ramp977(samples: usize) -> Vec<f32> {
    (0..samples)
        .map(|i| (i % 977) as f32 / 977.0 - 0.5)
        .collect()
}

/// Noise in `-amplitude..amplitude`, the same on every run. It never repeats within a test.
pub fn noise(frames: usize, seed: u64, amplitude: f32) -> &'static [f32] {
    let mut random = Lcg(seed);
    leak(
        (0..frames * 2)
            .map(|_| amplitude * ((random.below(1 << 20) as f32 / (1 << 19) as f32) - 1.0))
            .collect(),
    )
}

/// A small seeded generator for choices in the stress test.
pub struct Lcg(pub u64);

impl Lcg {
    pub fn below(&mut self, bound: u64) -> u64 {
        self.0 = self
            .0
            .wrapping_mul(6_364_136_223_846_793_005)
            .wrapping_add(1_442_695_040_888_963_407);
        (self.0 >> 33) % bound
    }
}

/// Renders `frames` frames in buffers of `block` frames.
pub fn render_blocks(engine: &Engine, channels: usize, frames: usize, block: usize) -> Vec<f32> {
    let mut out = vec![0.0; frames * channels];
    for buffer in out.chunks_mut(block * channels) {
        engine.render_into(buffer, channels as u32);
    }
    out
}

/// One channel of an interleaved buffer.
pub fn channel(buffer: &[f32], channels: usize, index: usize) -> Vec<f32> {
    buffer
        .chunks_exact(channels)
        .map(|frame| frame[index])
        .collect()
}

/// `ToneLevel`: the peak amplitude of one tone (a single DFT bin), in dBFS.
pub fn dbfs(buffer: &[f32], channels: usize, index: usize, hz: f64) -> f64 {
    let w = std::f64::consts::TAU * hz / RATE as f64;
    let (mut re, mut im) = (0.0_f64, 0.0_f64);
    let samples = channel(buffer, channels, index);
    for (f, &x) in samples.iter().enumerate() {
        re += f64::from(x) * (w * f as f64).cos();
        im -= f64::from(x) * (w * f as f64).sin();
    }
    let amplitude = 2.0 * (re * re + im * im).sqrt() / samples.len() as f64;
    if amplitude <= 0.0 {
        f64::NEG_INFINITY
    } else {
        20.0 * amplitude.log10()
    }
}

/// xUnit's `Assert.Equal(expected, actual, places)`: both rounded to `places` decimals are equal.
pub fn assert_places(expected: f64, actual: f64, places: i32) {
    let scale = 10_f64.powi(places);
    assert!(
        (expected * scale).round_ties_even() == (actual * scale).round_ties_even(),
        "expected {expected}, got {actual} ({places} places)"
    );
}

pub fn set_cue(engine: &Engine, deck: u32) {
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_cue(e, deck, 1, std::ptr::null_mut()) });
}

pub fn set_master_cue(engine: &Engine, on: bool) {
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_bus_set_master_cue(e, u32::from(on), std::ptr::null_mut()) });
}

/// `None`: the knob has not been turned.
pub fn set_headphone_mix(engine: &Engine, mix: Option<(f32, f32)>) {
    let set = u32::from(mix.is_some());
    let (cue, master) = mix.unwrap_or((0.0, 0.0));
    // SAFETY: a live handle.
    engine
        .order(|e| unsafe { sh_bus_set_headphone_mix(e, set, cue, master, std::ptr::null_mut()) });
}

pub fn set_effect_tempo(engine: &Engine, deck: u32, bpm: f64) {
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_effect_tempo(e, deck, bpm, std::ptr::null_mut()) });
}

pub fn set_stem_gain(engine: &Engine, deck: u32, stem: u32, gain: f32) {
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_stem_gain(e, deck, stem, gain, std::ptr::null_mut()) });
}

pub fn unload(engine: &Engine, deck: u32) {
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_unload(e, deck, std::ptr::null_mut()) });
}

pub fn tap_arm(engine: &Engine, on: bool) {
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_tap_arm(e, u32::from(on), std::ptr::null_mut()) });
}

/// Everything waiting in the recording ring, up to `capacity` frames.
pub fn tap_read(engine: &Engine, capacity: usize) -> Vec<f32> {
    let mut stereo = vec![0.0; capacity * 2];
    let mut frames = 0;
    // SAFETY: a live handle, room for `capacity` frames and a live local.
    let code = unsafe {
        sh_tap_read(
            engine.handle,
            stereo.as_mut_ptr(),
            capacity as u32,
            &mut frames,
        )
    };
    assert_eq!(code, SH_OK);
    stereo.truncate(frames as usize * 2);
    stereo
}

/// The handle, for a second thread. The C interface is made to be called from any thread.
#[derive(Clone, Copy)]
pub struct Handle(pub *mut sh_engine);

// SAFETY: every exported function may be called on any thread; the engine outlives the scoped threads that use this.
unsafe impl Send for Handle {}
