//! One thread renders while another gives orders: twins of `ScratchSeekTests.cs`, `StemMixSeekTests.cs` and
//! `VarispeedReaderSafetyTests.Two_decks_survive_scratches_pauses_and_stem_handovers_while_playing`.

mod engine_support;
mod parity_support;

use std::sync::atomic::{AtomicBool, AtomicU64, Ordering};
use std::time::{Duration, Instant};

use engine_support::*;
use parity_support::*;
use sholto_engine::abi::*;

/// Stops the render thread when the ordering side is done, or panics, so that the scope can end.
struct StopOnDrop<'a>(&'a AtomicBool);

impl Drop for StopOnDrop<'_> {
    fn drop(&mut self) {
        self.0.store(true, Ordering::Release);
    }
}

/// Ten thousand seeks while the deck is read, each with a known number of buffers around it: the reader parks once it
/// has rendered `limit` buffers. None may be lost.
fn seeks_are_never_lost(engine: &Engine, name: &str) {
    const SEEKS: u64 = 10_000;
    const BUFFER_FRAMES: usize = 64;
    const BUFFER_SAMPLES: u64 = 128;
    /// Buffers granted to run while the seek is given.
    const FREE_READS: u64 = 2;

    let (reads, limit) = (AtomicU64::new(0), AtomicU64::new(0));
    let done = AtomicBool::new(false);
    let handle = Handle(engine.handle);
    let mut wrong = 0;
    let mut first_wrong = None;
    std::thread::scope(|scope| {
        let reader = scope.spawn({
            let (reads, limit, done) = (&reads, &limit, &done);
            move || {
                let handle = handle;
                let mut buffer = [0.0_f32; BUFFER_FRAMES * 2];
                while !done.load(Ordering::Acquire) {
                    if reads.load(Ordering::Acquire) >= limit.load(Ordering::Acquire) {
                        std::thread::yield_now();
                        continue;
                    }
                    // SAFETY: a live handle and room for 64 stereo frames.
                    let code = unsafe {
                        sh_render(handle.0, buffer.as_mut_ptr(), BUFFER_FRAMES as u32, 2)
                    };
                    assert_eq!(code, SH_OK);
                    reads.fetch_add(1, Ordering::Release);
                }
            }
        });
        let _stop = StopOnDrop(&done);
        for i in 0..SEEKS {
            // Frame-aligned targets, far apart, with room for every buffer below.
            let target = (i * 977 % 1500) * BUFFER_SAMPLES;
            let start = reads.load(Ordering::Acquire);
            limit.store(start + FREE_READS, Ordering::Release);
            engine.seek(0, target);
            limit.store(start + FREE_READS + 1, Ordering::Release);
            let deadline = Instant::now() + Duration::from_secs(30);
            while reads.load(Ordering::Acquire) < start + FREE_READS + 1
                && !reader.is_finished()
                && Instant::now() < deadline
            {
                std::thread::yield_now();
            }
            if reads.load(Ordering::Acquire) < start + FREE_READS + 1 {
                break;
            }
            // The seek was taken by one of the last buffers; every buffer after it moved on by exactly one.
            let advanced = engine.state(0).position - target as f64;
            let ok = advanced > 0.0
                && advanced <= ((FREE_READS + 1) * BUFFER_SAMPLES) as f64
                && advanced % BUFFER_SAMPLES as f64 == 0.0;
            if !ok {
                wrong += 1;
                first_wrong.get_or_insert(i);
            }
        }
    });
    assert_eq!(
        reads.load(Ordering::Acquire),
        limit.load(Ordering::Acquire),
        "{name}: the reader stalled"
    );
    assert_eq!(
        wrong, 0,
        "{name}: seeks lost or misplaced, first at {first_wrong:?}"
    );
}

#[test]
fn a_seek_given_while_a_track_is_rendered_is_never_lost() {
    let mut engine = Engine::new();
    engine.load(0, flat(100_000, 0.0));
    engine.play(0, true);
    seeks_are_never_lost(&engine, "track");
}

#[test]
fn a_seek_given_while_stems_are_rendered_is_never_lost() {
    let mut engine = Engine::new();
    engine.stems(0, [flat(100_000, 0.0); 4], true);
    engine.play(0, true);
    seeks_are_never_lost(&engine, "stems");
}

#[test]
fn two_decks_survive_scratches_pauses_and_stem_handovers_while_playing() {
    const TRACK_FRAMES: usize = 100_000;
    const FRAMES: usize = 960;
    // The plain sum of the decks, so that a runaway sample is seen and not limited away.
    let mut engine = Engine::with(transparent());
    let track = noise(TRACK_FRAMES, 15, 0.5);
    let quiet = leak(vec![0.0; TRACK_FRAMES * 2]);
    for deck in 0..2 {
        engine.load(deck, track);
        engine.play(deck, true);
    }
    let callbacks = AtomicU64::new(0);
    let stop = AtomicBool::new(false);
    let handle = Handle(engine.handle);
    let mut random = Lcg(16);
    std::thread::scope(|scope| {
        let audio = scope.spawn({
            let (callbacks, stop) = (&callbacks, &stop);
            move || {
                let handle = handle;
                let mut buffer = vec![0.0_f32; FRAMES * 2];
                while !stop.load(Ordering::Acquire) {
                    // SAFETY: a live handle and room for 960 stereo frames.
                    let code =
                        unsafe { sh_render(handle.0, buffer.as_mut_ptr(), FRAMES as u32, 2) };
                    assert_eq!(code, SH_OK);
                    if let Some(sample) = buffer.iter().find(|s| s.is_nan() || s.abs() >= 8.0) {
                        panic!("sample {sample}");
                    }
                    callbacks.fetch_add(1, Ordering::Release);
                }
            }
        });
        let _stop = StopOnDrop(&stop);
        for i in 0..4_000 {
            if audio.is_finished() {
                break;
            }
            let deck = random.below(2) as u32;
            match random.below(8) {
                0 => {
                    engine.speed(deck, 1.024);
                    engine.key_lock(deck, true);
                }
                1 => engine.seek(deck, random.below(TRACK_FRAMES as u64) * 2),
                2 => engine.speed(deck, 1.0),
                3 => engine.play(deck, random.below(2) == 0),
                4 => {
                    engine.speed(deck, 1.024);
                    engine.stems(deck, [track, quiet, quiet, quiet], false);
                }
                // The platter: vinyl, any speed.
                _ => {
                    engine.key_lock(deck, false);
                    engine.speed(deck, random.below(24_000) as f32 / 1000.0 - 12.0);
                }
            }
            // Reads the releases, so that the loans never run out.
            engine.events();
            // Now and then let the sound side catch up, so that the orders are spread over many buffers.
            if i % 8 == 0 {
                let seen = callbacks.load(Ordering::Acquire);
                // Two more buffers: the second began after the orders above.
                while callbacks.load(Ordering::Acquire) < seen + 2 && !audio.is_finished() {
                    std::thread::yield_now();
                }
            }
        }
    });
    assert!(callbacks.load(Ordering::Acquire) > 0);
    assert_eq!(engine.engine_state().faulted, 0);
}
