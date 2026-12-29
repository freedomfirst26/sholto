//! Timing: the twin of `Timing/AudioCallbackStampTests.cs`, and what the engine publishes of its own timing.

mod engine_support;

use engine_support::*;
use sholto_engine::abi::*;
use sholto_engine::state::Shared;

#[test]
fn the_stamp_sequence_is_odd_only_while_a_buffer_is_in_flight() {
    let (shared, mut publisher) = Shared::new(1, 0.25, 200, 400).expect("the blocks");
    // SAFETY: the pointer lives as long as `shared`, and only this thread writes.
    let read = || unsafe { shared.engine_state_ptr().read() };
    assert_eq!(read().stamp_sequence, 0);

    publisher.stamp_begin();
    assert_eq!(read().stamp_sequence & 1, 1);

    publisher.stamp_end(1234);
    let state = read();
    assert_eq!((state.stamp_sequence, state.stamp_ticks), (2, 1234));
}

/// The number of durations and of gaps recorded.
fn recorded(engine: &Engine) -> (u64, u64) {
    let mut durations = [0_u64; 512];
    let mut gaps = [0_u64; 512];
    let mut max_ms = [0.0_f64; 2];
    // SAFETY: a live handle and room for every count given.
    let code = unsafe {
        sh_timing_snapshot(
            engine.handle,
            durations.as_mut_ptr(),
            512,
            gaps.as_mut_ptr(),
            512,
            max_ms.as_mut_ptr(),
        )
    };
    assert_eq!(code, SH_OK);
    (durations.iter().sum(), gaps.iter().sum())
}

#[test]
fn every_buffer_records_a_duration_and_every_buffer_but_the_first_a_gap() {
    let engine = Engine::new();
    for _ in 0..5 {
        engine.render(480);
    }
    assert_eq!(recorded(&engine), (5, 4));
    let state = engine.engine_state();
    assert_eq!((state.callbacks, state.deadline_micros), (5, 10_000));
}

#[test]
fn with_timing_off_nothing_is_recorded() {
    let mut config = sh_engine_config::default();
    config.options.timing_enabled = 0;
    let engine = Engine::with(config);
    engine.render(480);
    engine.render(480);
    assert_eq!(recorded(&engine), (0, 0));
    assert_eq!(engine.engine_state().deadline_micros, 0);
}
