//! The exported functions, called as C would.

use std::ffi::{CStr, c_char};
use std::sync::atomic::{AtomicU64, Ordering};

use sholto_engine::abi::*;

/// An engine that is destroyed when the test ends.
struct Engine(*mut sh_engine);

impl Engine {
    fn new() -> Self {
        Self::with(sh_engine_config::default()).expect("the default config works")
    }

    fn with(config: sh_engine_config) -> Result<Self, i32> {
        let mut engine = std::ptr::null_mut();
        // SAFETY: both pointers are to live locals.
        let code = unsafe { sh_engine_create(&config, &mut engine) };
        match code {
            SH_OK => Ok(Self(engine)),
            _ => {
                assert!(engine.is_null());
                Err(code)
            }
        }
    }

    fn render(&self, frames: u32) -> (i32, Vec<f32>) {
        let mut out = vec![1.0f32; frames as usize * 2];
        // SAFETY: a live handle and `frames * 2` floats.
        let code = unsafe { sh_render(self.0, out.as_mut_ptr(), frames, 2) };
        (code, out)
    }

    /// Reads one field of a deck's block with an acquiring load.
    fn deck_applied(&self, deck: u32) -> u64 {
        // SAFETY: a live handle.
        let state = unsafe { sh_deck_state_ptr(self.0, deck) };
        assert!(!state.is_null());
        // SAFETY: the block lives as long as the engine, and the field is an aligned u64 written atomically.
        unsafe {
            AtomicU64::from_ptr((&raw const (*state).applied_seq).cast_mut())
                .load(Ordering::Acquire)
        }
    }

    fn engine_state(&self) -> sh_engine_state {
        // SAFETY: a live handle.
        let state = unsafe { sh_engine_state_ptr(self.0) };
        // SAFETY: valid while the engine lives, and nothing renders while this test reads.
        unsafe { state.read() }
    }

    fn play(&self, deck: u32) -> Result<u64, i32> {
        let mut seq = 0;
        // SAFETY: a live handle and a live local.
        match unsafe { sh_deck_play(self.0, deck, 1, &mut seq) } {
            SH_OK => Ok(seq),
            code => Err(code),
        }
    }

    fn load(&self, id: u64, samples: &[f32]) -> i32 {
        let buffer = sh_buffer {
            id,
            samples: samples.as_ptr(),
            sample_count: samples.len() as u64,
        };
        // SAFETY: every caller keeps `samples` alive and unwritten until the engine is gone.
        unsafe { sh_deck_load_track(self.0, 0, buffer, std::ptr::null_mut()) }
    }

    fn unload(&self) {
        // SAFETY: a live handle.
        let code = unsafe { sh_deck_unload(self.0, 0, std::ptr::null_mut()) };
        assert_eq!(code, SH_OK);
    }

    fn poll(&self) -> Vec<sh_event> {
        let mut events = [sh_event::default(); 512];
        let mut count = 0;
        // SAFETY: a live handle, room for 512.
        let code = unsafe { sh_events_poll(self.0, events.as_mut_ptr(), 512, &mut count) };
        assert_eq!(code, SH_OK);
        events[..count as usize].to_vec()
    }
}

impl Drop for Engine {
    fn drop(&mut self) {
        // SAFETY: the handle is ours and not used again.
        assert_eq!(unsafe { sh_engine_destroy(self.0) }, SH_OK);
    }
}

fn last_error() -> String {
    let text = sh_last_error();
    // SAFETY: nul-terminated, and read before this thread calls the library again.
    unsafe { CStr::from_ptr(text) }
        .to_string_lossy()
        .into_owned()
}

#[test]
fn a_bad_config_is_refused() {
    let small = sh_engine_config {
        struct_size: 4,
        ..Default::default()
    };
    assert_eq!(Engine::with(small).err(), Some(SH_ERR_VERSION));
    let no_decks = sh_engine_config {
        deck_count: 0,
        ..Default::default()
    };
    assert_eq!(Engine::with(no_decks).err(), Some(SH_ERR_ARG));
    assert!(last_error().contains("deck_count"));
}

#[test]
fn wrong_decks_stems_and_effects_are_refused() {
    let engine = Engine::new();
    assert_eq!(engine.play(2), Err(SH_ERR_ARG));
    let mut seq = 0;
    // SAFETY: a live handle and a live local, for each call.
    unsafe {
        assert_eq!(
            sh_deck_set_stem_gain(engine.0, 0, 4, 1.0, &mut seq),
            SH_ERR_ARG
        );
        assert_eq!(
            sh_deck_set_effect_param(engine.0, 0, 10, 0, 1.0, &mut seq),
            SH_ERR_ARG
        );
        assert_eq!(sh_deck_reset_effect(engine.0, 0, 10, &mut seq), SH_ERR_ARG);
        assert_eq!(
            sh_deck_reset_effect(engine.0, 0, SH_ALL_EFFECTS, &mut seq),
            SH_OK
        );
        assert_eq!(
            sh_deck_play(std::ptr::null_mut(), 0, 1, &mut seq),
            SH_ERR_ARG
        );
        assert!(sh_deck_state_ptr(engine.0, 2).is_null());
    }
    assert_eq!(seq, 1, "only the order that was taken used a number");
}

#[test]
fn applied_numbers_follow_the_render() {
    let engine = Engine::new();
    let first = engine.play(0).expect("queued");
    let second = engine.play(1).expect("queued");
    let mut bus = 0;
    // SAFETY: a live handle and a live local.
    let code = unsafe { sh_bus_set_master_cue(engine.0, 1, &mut bus) };
    assert_eq!(code, SH_OK);
    assert!(first < second && second < bus);
    assert_eq!(engine.deck_applied(0), 0);
    assert_eq!(engine.render(64).0, SH_OK);
    assert_eq!(
        (engine.deck_applied(0), engine.deck_applied(1)),
        (first, second)
    );
    let state = engine.engine_state();
    assert_eq!((state.applied_seq, state.callbacks), (bus, 1));
    assert_eq!(state.stamp_sequence % 2, 0);
    assert!(state.stamp_ticks > 0 && state.stamp_ticks <= sh_now_ticks());
}

#[test]
fn a_full_queue_is_an_error_and_loses_nothing() {
    let engine = Engine::new();
    let mut last = 0;
    for _ in 0..4096 {
        last = engine.play(0).expect("room");
    }
    assert_eq!(engine.play(0), Err(SH_ERR_QUEUE_FULL));
    assert_eq!(engine.load(1, &[0.0; 4]), SH_ERR_QUEUE_FULL);
    assert_eq!(engine.render(16).0, SH_OK);
    assert_eq!(engine.deck_applied(0), last);
    assert!(engine.poll().is_empty(), "the refused load lent nothing");
}

#[test]
fn a_loan_ends_with_its_release_event() {
    let samples = [0.0f32; 8];
    let engine = Engine::new();
    assert_eq!(engine.load(7, &samples), SH_OK);
    assert_eq!(engine.load(7, &samples), SH_ERR_ARG, "the id is still out");
    assert_eq!(engine.render(16).0, SH_OK);
    assert!(engine.poll().is_empty(), "the deck is still using it");
    engine.unload();
    assert_eq!(engine.render(16).0, SH_OK);
    // Let go is not released: the id stays taken until the event is read.
    assert_eq!(engine.load(7, &samples), SH_ERR_ARG);
    let released: Vec<(u32, u64)> = engine.poll().iter().map(|e| (e.kind, e.a)).collect();
    assert_eq!(released, [(SH_EV_BUFFER_RELEASED, 7)]);
    assert_eq!(engine.load(7, &samples), SH_OK);
}

#[test]
fn bad_buffers_and_too_many_loans_are_refused() {
    let samples = [0.0f32; 4];
    let engine = Engine::new();
    assert_eq!(engine.load(0, &samples), SH_ERR_ARG);
    assert_eq!(engine.load(1, &samples[..3]), SH_ERR_ARG, "half a frame");
    for id in 1..=u64::from(SH_MAX_BORROWED_BUFFERS) {
        assert_eq!(engine.load(id, &samples), SH_OK);
    }
    assert_eq!(engine.load(1000, &samples), SH_ERR_STATE);
}

#[test]
fn stems_are_lent_all_or_none() {
    let samples = [0.0f32; 4];
    let engine = Engine::new();
    let stem = |id| sh_buffer {
        id,
        samples: samples.as_ptr(),
        sample_count: 4,
    };
    let repeated = [stem(1), stem(2), stem(3), stem(1)];
    let good = [stem(1), stem(2), stem(3), stem(4)];
    // SAFETY: four structs each, over `samples`, which outlives the engine.
    unsafe {
        let null = std::ptr::null_mut();
        assert_eq!(
            sh_deck_switch_to_stems(engine.0, 0, repeated.as_ptr(), 0, null),
            SH_ERR_ARG
        );
        assert_eq!(
            sh_deck_switch_to_stems(engine.0, 0, good.as_ptr(), 1, null),
            SH_OK
        );
    }
    engine.render(16);
    assert!(engine.poll().is_empty(), "the deck is still using them");
    engine.unload();
    engine.render(16);
    let ids: Vec<u64> = engine.poll().iter().map(|e| e.a).collect();
    assert_eq!(ids, [1, 2, 3, 4]);
}

#[test]
fn a_panic_in_the_sound_path_is_silence_and_a_fault_not_a_crash() {
    let engine = Engine::new();
    // SAFETY: a live handle.
    unsafe { &*engine.0 }.request_test_panic();
    let (code, out) = engine.render(32);
    assert_eq!(code, SH_ERR_PANIC);
    assert!(out.iter().all(|&s| s == 0.0));
    assert!(!last_error().is_empty());
    let state = engine.engine_state();
    assert_eq!((state.faulted, state.stamp_sequence % 2), (1, 0));
    assert_eq!(engine.poll().first().map(|e| e.kind), Some(SH_EV_FAULT));
    assert!(engine.poll().is_empty(), "the fault is reported once");
    let mut text = [0 as c_char; 64];
    // SAFETY: a live handle, room for 64.
    let code = unsafe { sh_fault_text(engine.0, text.as_mut_ptr(), 64) };
    assert_eq!(code, SH_OK);
    // SAFETY: nul-terminated by the call.
    let fault = unsafe { CStr::from_ptr(text.as_ptr()) };
    assert_eq!(fault.to_bytes(), b"test panic in the sound path");
    assert_eq!(engine.render(32).0, SH_ERR_FAULTED);
    assert_eq!(engine.play(0), Err(SH_ERR_FAULTED));
}

#[test]
fn a_panic_in_an_exported_body_returns_the_panic_code() {
    let code = sholto_engine::fault::guard(|| panic!("forced"));
    assert_eq!(code, SH_ERR_PANIC);
    assert_eq!(last_error(), "forced");
}

#[test]
fn render_refuses_a_block_it_was_not_built_for() {
    let engine = Engine::new();
    assert_eq!(engine.render(4801).0, SH_ERR_ARG);
    assert_eq!(engine.render(0).0, SH_OK);
}

/// A device config naming a card that no machine has, so the answer does not depend on where this runs.
fn no_such_card() -> sh_device_config {
    let mut name = [0; 256];
    for (to, from) in name.iter_mut().zip(b"no such card") {
        *to = *from;
    }
    sh_device_config {
        struct_size: size_of::<sh_device_config>() as u32,
        name,
        channels: 2,
        period_ms: 20,
        periods: 3,
    }
}

#[test]
fn a_device_that_cannot_be_opened_leaves_the_engine_able_to_render() {
    let engine = Engine::new();
    // SAFETY: a live handle and a live local.
    unsafe {
        assert_eq!(sh_device_start(engine.0, &no_such_card()), SH_ERR_DEVICE);
        assert_eq!(sh_device_stop(engine.0), SH_OK);
    }
    assert_eq!(engine.render(16).0, SH_OK);
}

#[test]
fn a_device_is_refused_for_an_engine_at_another_rate() {
    let config = sh_engine_config {
        sample_rate: 44_100,
        ..Default::default()
    };
    let engine = Engine::with(config).expect("another rate works without a device");
    // SAFETY: a live handle and a live local.
    unsafe { assert_eq!(sh_device_start(engine.0, &no_such_card()), SH_ERR_ARG) };
}
