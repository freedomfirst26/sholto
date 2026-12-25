//! A dying tail must not slow the sound down. Numbers close to zero (denormals) cost an x86 processor up to a hundred
//! times more. On a sound card the processor's flush-to-zero is on (`DenormalsOff`), so that is how the limit is
//! measured. Offline it is off (amendment 22) and a tail is several times slower, in both engines' code alike; that
//! number is only printed (amendment 60).
//!
//! Release builds only: `cargo test --release -p sholto-engine --test time_per_block --test time_denormals`.

mod engine_support;

use std::time::{Duration, Instant};

use engine_support::*;
use sholto_engine::abi::*;
use sholto_engine::device::DenormalsOff;

const FRAMES: usize = 128;
const RATE: usize = 48_000;
/// Half a second of blocks.
const WINDOW: usize = RATE / 2 / FRAMES;
/// Half a second of sound, then the tail.
const BURST_FRAMES: usize = RATE / 2;
const SECONDS: usize = 30;
/// A tail block may take this many times what a loud one does. Denormals cost far more than this.
const SLOWDOWN_LIMIT: u32 = 3;
/// Room for the clock's own noise when blocks take next to no time.
const SLACK: Duration = Duration::from_micros(20);

const EQ3: u32 = 1;
const ECHO: u32 = 2;
const REVERB: u32 = 6;
const FLANGER: u32 = 7;
const FILTER: u32 = 9;

fn median(times: &[Duration]) -> Duration {
    let mut sorted = times.to_vec();
    sorted.sort_unstable();
    sorted[sorted.len() / 2]
}

#[test]
#[cfg_attr(debug_assertions, ignore = "timing: run with --release")]
fn a_decaying_tail_costs_no_more_than_the_sound_that_made_it() {
    let (loud, tail) = loud_and_slowest_tail();
    println!("offline: loud {loud:?}, slowest tail window {tail:?}");

    let as_on_a_card = DenormalsOff::new();
    let (loud, tail) = loud_and_slowest_tail();
    drop(as_on_a_card);
    println!("on a sound card: loud {loud:?}, slowest tail window {tail:?}");
    assert!(
        tail <= loud * SLOWDOWN_LIMIT + SLACK,
        "a tail block took {tail:?}, a loud one {loud:?}"
    );
}

/// The median block time of the burst, and of the slowest half second after it.
fn loud_and_slowest_tail() -> (Duration, Duration) {
    // A burst, then exact silence for the rest of the track, so the deck keeps playing and feeds the effects zeros.
    let mut samples = vec![0.0_f32; RATE * (SECONDS + 1) * 2];
    for (i, sample) in samples.iter_mut().take(BURST_FRAMES * 2).enumerate() {
        *sample = 0.5 * (((i / 2) % 96) as f32 / 48.0 - 1.0);
    }
    let mut engine = Engine::new();
    engine.load(0, leak(samples));
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_effect_tempo(e, 0, 240.0, NULL) });
    // A short echo repeats often, so it falls furthest; the short reverb falls fastest.
    engine.effect(0, ECHO, 1, 0.125);
    engine.effect(0, REVERB, 1, 1.0);
    for effect in [ECHO, REVERB, FLANGER] {
        engine.effect(0, effect, 0, 1.0);
    }
    for band in 0..3 {
        engine.effect(0, EQ3, band, 1.2);
    }
    engine.effect(0, FILTER, 0, 0.3);
    engine.play(0, true);

    let mut out = vec![0.0_f32; FRAMES * 2];
    let times: Vec<Duration> = (0..SECONDS * RATE / FRAMES)
        .map(|_| {
            let started = Instant::now();
            engine.render_into(&mut out, 2);
            started.elapsed()
        })
        .collect();
    assert!(engine.state(0).playing, "the track ran out");

    // The first window is the burst itself. The median of a window ignores the odd interruption.
    let loud = median(&times[..WINDOW]);
    let tail = times[WINDOW..].chunks_exact(WINDOW).map(median).max();
    (loud, tail.expect("the tail has windows"))
}
