//! The engine through its C interface, for the engine tests.

#![allow(dead_code)]

use std::sync::atomic::{AtomicU64, Ordering};

use sholto_engine::abi::*;

pub const NULL: *mut u64 = std::ptr::null_mut();

pub struct Engine {
    pub handle: *mut sh_engine,
    next_id: u64,
}

/// What a deck's block says.
#[derive(Debug, PartialEq)]
pub struct State {
    pub position: f64,
    pub playing: bool,
    pub loaded: u64,
    pub length: u64,
    pub stretched: bool,
}

impl Engine {
    pub fn new() -> Self {
        Self::with(sh_engine_config::default())
    }

    pub fn with(config: sh_engine_config) -> Self {
        let mut handle = std::ptr::null_mut();
        // SAFETY: both pointers are to live locals.
        let code = unsafe { sh_engine_create(&config, &mut handle) };
        assert_eq!(code, SH_OK);
        Self { handle, next_id: 1 }
    }

    fn buffer(&mut self, samples: &'static [f32]) -> sh_buffer {
        let id = self.next_id;
        self.next_id += 1;
        sh_buffer {
            id,
            samples: samples.as_ptr(),
            sample_count: samples.len() as u64,
        }
    }

    /// Returns the loan's id.
    pub fn load(&mut self, deck: u32, track: &'static [f32]) -> u64 {
        let buffer = self.buffer(track);
        // SAFETY: a live handle and samples that are never freed or written.
        let code = unsafe { sh_deck_load_track(self.handle, deck, buffer, NULL) };
        assert_eq!(code, SH_OK);
        buffer.id
    }

    /// Returns the four loans' ids.
    pub fn stems(&mut self, deck: u32, stems: [&'static [f32]; 4], now: bool) -> [u64; 4] {
        let buffers = stems.map(|stem| self.buffer(stem));
        // SAFETY: four structs over samples that are never freed or written.
        let code = unsafe {
            sh_deck_switch_to_stems(self.handle, deck, buffers.as_ptr(), u32::from(now), NULL)
        };
        assert_eq!(code, SH_OK);
        buffers.map(|buffer| buffer.id)
    }

    /// An order that lends nothing.
    pub fn order(&self, call: impl FnOnce(*mut sh_engine) -> i32) {
        assert_eq!(call(self.handle), SH_OK);
    }

    pub fn play(&self, deck: u32, playing: bool) {
        // SAFETY: a live handle.
        self.order(|e| unsafe { sh_deck_play(e, deck, u32::from(playing), NULL) });
    }

    pub fn seek(&self, deck: u32, sample: u64) {
        // SAFETY: a live handle.
        self.order(|e| unsafe { sh_deck_seek(e, deck, sample, NULL) });
    }

    pub fn speed(&self, deck: u32, speed: f32) {
        // SAFETY: a live handle.
        self.order(|e| unsafe { sh_deck_set_speed(e, deck, speed, NULL) });
    }

    pub fn key_lock(&self, deck: u32, on: bool) {
        // SAFETY: a live handle.
        self.order(|e| unsafe { sh_deck_set_key_lock(e, deck, u32::from(on), NULL) });
    }

    pub fn gain(&self, deck: u32, gain: f32) {
        // SAFETY: a live handle.
        self.order(|e| unsafe { sh_deck_set_master_gain(e, deck, gain, NULL) });
    }

    pub fn effect(&self, deck: u32, effect: u32, param: u32, value: f64) {
        // SAFETY: a live handle.
        self.order(|e| unsafe { sh_deck_set_effect_param(e, deck, effect, param, value, NULL) });
    }

    /// Stereo output.
    pub fn render(&self, frames: usize) -> Vec<f32> {
        let mut out = vec![0.0; frames * 2];
        self.render_into(&mut out, 2);
        out
    }

    pub fn render_into(&self, out: &mut [f32], channels: u32) {
        let frames = (out.len() / channels as usize) as u32;
        // SAFETY: a live handle and room for `frames * channels` floats.
        let code = unsafe { sh_render(self.handle, out.as_mut_ptr(), frames, channels) };
        assert_eq!(code, SH_OK);
    }

    pub fn events(&self) -> Vec<sh_event> {
        let mut events = [sh_event::default(); 512];
        let mut count = 0;
        // SAFETY: a live handle and room for 512.
        let code = unsafe { sh_events_poll(self.handle, events.as_mut_ptr(), 512, &mut count) };
        assert_eq!(code, SH_OK);
        events[..count as usize].to_vec()
    }

    pub fn released(&self) -> Vec<u64> {
        self.events()
            .iter()
            .filter(|e| e.kind == SH_EV_BUFFER_RELEASED)
            .map(|e| e.a)
            .collect()
    }

    pub fn state(&self, deck: u32) -> State {
        // SAFETY: a live handle and a deck it has; nothing renders while this test reads.
        let state = unsafe { sh_deck_state_ptr(self.handle, deck).read() };
        State {
            position: f64::from_bits(state.position_bits),
            playing: state.playing != 0,
            loaded: state.loaded,
            length: state.length_samples,
            stretched: state.stretched != 0,
        }
    }

    pub fn take_peak(&self, deck: u32) -> f32 {
        // SAFETY: a live handle and a deck it has; the field is an aligned u64 written atomically.
        let bits = unsafe {
            let state = sh_deck_state_ptr(self.handle, deck);
            AtomicU64::from_ptr((&raw const (*state).peak_bits).cast_mut())
                .swap(0, Ordering::AcqRel)
        };
        f32::from_bits(bits as u32)
    }

    pub fn engine_state(&self) -> sh_engine_state {
        // SAFETY: a live handle; nothing renders while this test reads.
        unsafe { sh_engine_state_ptr(self.handle).read() }
    }
}

impl Drop for Engine {
    fn drop(&mut self) {
        // SAFETY: the handle is ours and not used again.
        unsafe { sh_engine_destroy(self.handle) };
    }
}

/// A buffer for the life of the test process.
pub fn leak(samples: Vec<f32>) -> &'static [f32] {
    samples.leak()
}

/// A stereo track with the same value in every sample.
pub fn flat(frames: usize, value: f32) -> &'static [f32] {
    leak(vec![value; frames * 2])
}

/// A sawtooth that repeats every 480 frames, so that any read position can be told apart from its neighbours.
pub fn saw(frames: usize, amplitude: f32) -> &'static [f32] {
    leak(
        (0..frames * 2)
            .map(|i| amplitude * (((i / 2) % 480) as f32 / 240.0 - 1.0))
            .collect(),
    )
}
