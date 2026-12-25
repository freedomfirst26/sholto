//! A dying tail must not slow the sound down. Numbers close to zero (denormals) cost an x86 processor up to a hundred
//! times more unless the code flushes them. `sh_render` runs without the processor's flush-to-zero (amendment 22), so
//! this checks the flushes written into the effects themselves.
//!
//! Release builds only: `cargo test --release -p sholto-engine --test time_per_block --test time_denormals`.

mod engine_support;

use std::time::{Duration, Instant};

use engine_support::*;
use sholto_engine::abi::*;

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
    let limit = loud * SLOWDOWN_LIMIT + SLACK;
    let slowest = times[WINDOW..]
        .chunks_exact(WINDOW)
        .enumerate()
        .map(|(window, chunk)| (median(chunk), window + 1))
        .max();
    let (tail, at) = slowest.expect("the tail has windows");
    println!(
        "time per block: loud {loud:?}, slowest tail window {tail:?} at {}.{} s",
        at / 2,
        at % 2 * 5
    );
    assert!(
        tail <= limit,
        "a tail block took {tail:?}, a loud one {loud:?}"
    );
}
