//! The test-only loop, called as C would. Nothing here depends on how fast the machine is: a wait only gives up after
//! far longer than any machine needs.

use std::sync::atomic::{AtomicU64, Ordering};
use std::time::{Duration, Instant};

use sholto_engine::abi::*;

const FRAMES: u32 = 480;

/// An engine that is destroyed when the test ends.
struct Engine(*mut sh_engine);

impl Engine {
    fn new() -> Self {
        let mut engine = std::ptr::null_mut();
        // SAFETY: both pointers are to live locals.
        let code = unsafe { sh_engine_create(&sh_engine_config::default(), &mut engine) };
        assert_eq!(code, SH_OK);
        Self(engine)
    }

    fn start(&self, frames: u32, channels: u32) -> i32 {
        // SAFETY: a live handle.
        unsafe { sh_test_loop_start(self.0, frames, channels) }
    }

    fn stop(&self) -> i32 {
        // SAFETY: a live handle.
        unsafe { sh_test_loop_stop(self.0) }
    }

    fn render(&self) -> i32 {
        let mut out = [0.0f32; 32];
        // SAFETY: a live handle and 16 * 2 floats.
        unsafe { sh_render(self.0, out.as_mut_ptr(), 16, 2) }
    }

    /// One field of the engine's state block, read as the host reads it while the sound thread writes.
    fn state(&self, field: fn(*const sh_engine_state) -> *const u64) -> u64 {
        // SAFETY: a live handle.
        let state = unsafe { sh_engine_state_ptr(self.0) };
        assert!(!state.is_null());
        // SAFETY: an aligned u64 of a block that lives as long as the engine and is written atomically.
        unsafe { AtomicU64::from_ptr(field(state).cast_mut()).load(Ordering::Acquire) }
    }

    fn callbacks(&self) -> u64 {
        // SAFETY: only an address is taken.
        self.state(|s| unsafe { &raw const (*s).callbacks })
    }

    fn applied(&self) -> u64 {
        // SAFETY: only an address is taken.
        self.state(|s| unsafe { &raw const (*s).applied_seq })
    }

    fn thread_id(&self) -> u64 {
        // SAFETY: only an address is taken.
        self.state(|s| unsafe { &raw const (*s).audio_thread_id })
    }

    fn wait_for_callbacks(&self, count: u64) {
        let deadline = Instant::now() + Duration::from_secs(30);
        while self.callbacks() < count {
            assert!(Instant::now() < deadline, "the loop does not render");
            std::thread::sleep(Duration::from_millis(5));
        }
    }
}

impl Drop for Engine {
    fn drop(&mut self) {
        // SAFETY: the handle is ours and not used again.
        assert_eq!(unsafe { sh_engine_destroy(self.0) }, SH_OK);
    }
}

#[test]
fn it_renders_blocks_and_applies_orders() {
    let engine = Engine::new();
    assert_eq!(engine.start(FRAMES, 2), SH_OK);
    let mut seq = 0;
    // SAFETY: a live handle and a live local.
    unsafe { assert_eq!(sh_bus_set_master_cue(engine.0, 1, &mut seq), SH_OK) };
    engine.wait_for_callbacks(3);
    let deadline = Instant::now() + Duration::from_secs(30);
    while engine.applied() < seq {
        assert!(Instant::now() < deadline, "the order was not applied");
        std::thread::sleep(Duration::from_millis(5));
    }
    assert_eq!(engine.thread_id(), 0, "not a device thread");
    assert_eq!(engine.stop(), SH_OK);
}

#[test]
fn it_is_the_only_sound_thread_while_it_runs() {
    let engine = Engine::new();
    assert_eq!(engine.start(FRAMES, 4), SH_OK);
    assert_eq!(engine.render(), SH_ERR_STATE);
    assert_eq!(engine.start(FRAMES, 2), SH_ERR_STATE);
    let config = sh_device_config {
        struct_size: size_of::<sh_device_config>() as u32,
        name: [0; 256],
        channels: 2,
        period_ms: 20,
        periods: 3,
    };
    // SAFETY: a live handle and a live local. No card is opened: the sound side is taken.
    unsafe {
        assert_eq!(sh_device_start(engine.0, &config), SH_ERR_STATE);
        // There is no device to stop, and asking leaves the loop alone.
        assert_eq!(sh_device_stop(engine.0), SH_OK);
    }
    assert_eq!(engine.render(), SH_ERR_STATE);
    assert_eq!(engine.stop(), SH_OK);
}

#[test]
fn after_a_stop_nothing_renders_and_it_can_start_again() {
    let engine = Engine::new();
    assert_eq!(engine.stop(), SH_ERR_STATE);
    assert_eq!(engine.start(FRAMES, 2), SH_OK);
    engine.wait_for_callbacks(1);
    assert_eq!(engine.stop(), SH_OK);
    assert_eq!(engine.stop(), SH_ERR_STATE);
    let stopped_at = engine.callbacks();
    std::thread::sleep(Duration::from_millis(50));
    assert_eq!(engine.callbacks(), stopped_at);
    assert_eq!(engine.render(), SH_OK);
    let before = engine.callbacks();
    assert_eq!(engine.start(FRAMES, 4), SH_OK);
    engine.wait_for_callbacks(before + 2);
    assert_eq!(engine.stop(), SH_OK);
}

#[test]
fn a_bad_block_is_refused_and_takes_nothing() {
    let engine = Engine::new();
    let most = sh_engine_config::default().max_block_frames;
    for (frames, channels) in [
        (0, 2),
        (most + 1, 2),
        (FRAMES, 0),
        (FRAMES, 1),
        (FRAMES, 3),
        (FRAMES, 6),
    ] {
        assert_eq!(
            engine.start(frames, channels),
            SH_ERR_ARG,
            "{frames} frames, {channels} channels"
        );
    }
    assert_eq!(engine.render(), SH_OK);
    // SAFETY: a null handle is refused before it is used.
    unsafe {
        assert_eq!(
            sh_test_loop_start(std::ptr::null_mut(), FRAMES, 2),
            SH_ERR_ARG
        );
        assert_eq!(sh_test_loop_stop(std::ptr::null_mut()), SH_ERR_ARG);
    }
}

#[test]
fn destroy_stops_a_running_loop() {
    let samples = vec![0.25f32; 9600];
    let engine = Engine::new();
    let track = sh_buffer {
        id: 1,
        samples: samples.as_ptr(),
        sample_count: samples.len() as u64,
    };
    // SAFETY: a live handle; `samples` outlives the engine and is not written.
    unsafe {
        assert_eq!(
            sh_deck_load_track(engine.0, 0, track, std::ptr::null_mut()),
            SH_OK
        );
    }
    assert_eq!(engine.start(FRAMES, 2), SH_OK);
    engine.wait_for_callbacks(1);
    drop(engine);
    drop(samples);
}
