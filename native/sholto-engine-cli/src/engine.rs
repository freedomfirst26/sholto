//! The engine through its C interface, with no device.

use std::ffi::CStr;
use std::sync::Arc;
use std::sync::atomic::{AtomicU64, Ordering};

use sholto_engine::abi::*;

/// What a deck's state block and its events say after a block.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct DeckState {
    /// Whole interleaved samples, as the C# playback reports its position.
    pub position: f64,
    pub playing: bool,
    pub loaded: u64,
    /// End-of-track events so far.
    pub ends: u64,
    /// The post-fader peak since it was last taken.
    pub peak: f32,
}

pub struct Engine {
    handle: *mut sh_engine,
    /// Every buffer lent, kept until the engine is destroyed (this field outlives `drop`'s call).
    lent: Vec<Arc<Vec<f32>>>,
    ends: Vec<u64>,
    next_id: u64,
}

fn check(code: i32) -> Result<(), String> {
    if code == SH_OK {
        return Ok(());
    }
    // SAFETY: nul-terminated, and copied before this thread calls the library again.
    let text = unsafe { CStr::from_ptr(sh_last_error()) };
    Err(format!("engine error {code}: {}", text.to_string_lossy()))
}

impl Engine {
    pub fn new(deck_count: u32, max_block_frames: u32) -> Result<Self, String> {
        let config = sh_engine_config {
            deck_count,
            max_block_frames,
            ..sh_engine_config::default()
        };
        let mut handle = std::ptr::null_mut();
        // SAFETY: both pointers are to live locals.
        check(unsafe { sh_engine_create(&config, &mut handle) })?;
        Ok(Self {
            handle,
            lent: Vec::new(),
            ends: vec![0; deck_count as usize],
            next_id: 1,
        })
    }

    pub fn handle(&self) -> *mut sh_engine {
        self.handle
    }

    fn buffer(&mut self, samples: &Arc<Vec<f32>>) -> sh_buffer {
        self.lent.push(Arc::clone(samples));
        let id = self.next_id;
        self.next_id += 1;
        sh_buffer {
            id,
            samples: samples.as_ptr(),
            sample_count: samples.len() as u64,
        }
    }

    pub fn load_track(&mut self, deck: u32, track: &Arc<Vec<f32>>) -> Result<(), String> {
        let buffer = self.buffer(track);
        // SAFETY: a live handle; `lent` keeps the samples, unwritten, until the engine is destroyed.
        check(unsafe { sh_deck_load_track(self.handle, deck, buffer, std::ptr::null_mut()) })
    }

    pub fn switch_to_stems(
        &mut self,
        deck: u32,
        stems: &[Arc<Vec<f32>>; 4],
        now: bool,
    ) -> Result<(), String> {
        let buffers = stems.each_ref().map(|stem| self.buffer(stem));
        let null = std::ptr::null_mut();
        // SAFETY: four structs, each over samples `lent` keeps until the engine is destroyed.
        check(unsafe {
            sh_deck_switch_to_stems(self.handle, deck, buffers.as_ptr(), u32::from(now), null)
        })
    }

    /// An order that lends nothing: `call` is one of the `sh_*` order functions.
    pub fn order(&self, call: impl FnOnce(*mut sh_engine, *mut u64) -> i32) -> Result<(), String> {
        check(call(self.handle, std::ptr::null_mut()))
    }

    /// Renders one block into `out`, `channels` interleaved, then reads the events.
    pub fn render(&mut self, out: &mut [f32], channels: u32) -> Result<(), String> {
        let frames = (out.len() / channels as usize) as u32;
        // SAFETY: a live handle and `frames * channels` floats, none of them lent.
        check(unsafe { sh_render(self.handle, out.as_mut_ptr(), frames, channels) })?;
        self.poll()
    }

    fn poll(&mut self) -> Result<(), String> {
        let mut events = [sh_event::default(); 64];
        loop {
            let mut count = 0;
            // SAFETY: a live handle, room for 64.
            check(unsafe { sh_events_poll(self.handle, events.as_mut_ptr(), 64, &mut count) })?;
            if count == 0 {
                return Ok(());
            }
            for event in events.iter().take(count as usize) {
                match event.kind {
                    SH_EV_END_OF_TRACK => {
                        if let Some(ends) = self.ends.get_mut(event.deck as usize) {
                            *ends += 1;
                        }
                    }
                    SH_EV_FAULT => return Err("the engine has faulted".into()),
                    SH_EV_ORDER_DROPPED => return Err(format!("order {} was dropped", event.a)),
                    _ => {}
                }
            }
        }
    }

    /// Reads a deck's block and takes its peak.
    pub fn deck_state(&self, deck: u32) -> Result<DeckState, String> {
        // SAFETY: a live handle.
        let state = unsafe { sh_deck_state_ptr(self.handle, deck) };
        if state.is_null() {
            return Err(format!("no deck {deck}"));
        }
        // SAFETY: the block lives as long as the engine; every field is an aligned u64 the engine writes atomically.
        let field = |pointer: *const u64| unsafe { AtomicU64::from_ptr(pointer.cast_mut()) };
        // SAFETY: `state` is not null, and only addresses of its fields are taken.
        let (position, playing, loaded, peak) = unsafe {
            (
                &raw const (*state).position_bits,
                &raw const (*state).playing,
                &raw const (*state).loaded,
                &raw const (*state).peak_bits,
            )
        };
        let load = |pointer| field(pointer).load(Ordering::Acquire);
        Ok(DeckState {
            position: f64::from_bits(load(position)).trunc(),
            playing: load(playing) != 0,
            loaded: load(loaded),
            ends: self.ends.get(deck as usize).copied().unwrap_or(0),
            peak: f32::from_bits(field(peak).swap(0, Ordering::AcqRel) as u32),
        })
    }
}

impl Drop for Engine {
    fn drop(&mut self) {
        // SAFETY: the handle is ours and not used again; the lent buffers are dropped after this returns.
        unsafe { sh_engine_destroy(self.handle) };
    }
}
