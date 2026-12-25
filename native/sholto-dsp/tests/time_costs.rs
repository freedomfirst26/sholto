//! The twins of the two C# speed tests left to the speed pass: `KeyLockProviderTests.Four_stems_stretched_cost_under_5_percent`
//! and `SincVarispeedQualityTests.A_callback_costs_under_5_percent_of_its_budget`, with the same signals and limits.
//!
//! Release builds only: `cargo test --release -p sholto-dsp --test time_costs -- --nocapture --test-threads=1`.
//! Each cost is the fastest of several runs, so an interrupted run on a busy machine does not read as cost.

mod source_support;

use std::time::{Duration, Instant};

use sholto_dsp::source::Audio;
use source_support::{Rig, Stems, noise, sine};

const RATE: usize = 48_000;
const RUNS: usize = 5;

#[test]
#[cfg_attr(debug_assertions, ignore = "timing: run with --release")]
fn four_stems_stretched_cost_under_5_percent() {
    const BUFFER: usize = 960;
    let frames = 12 * RATE;
    // The fourth stem is noise at 0.2, the others sines.
    let quiet: Vec<f32> = noise(frames, 1234).iter().map(|s| s * 0.4).collect();
    let stems = Stems([
        sine(frames, 100.0),
        sine(frames, 1000.0),
        sine(frames, 300.0),
        quiet,
    ]);
    let mut out = vec![0.0; BUFFER * 2];
    let mut fastest = Duration::MAX;
    for _ in 0..RUNS {
        let mut rig = Rig::new();
        rig.deck.load(stems.samples() as u64);
        rig.switch_now(&stems);
        rig.deck.set_key_lock(true);
        rig.deck.set_speed(1.08);
        let audio = Audio::Stems(stems.slices());
        rig.deck.read(&rig.kernel, audio, &mut out);

        let started = Instant::now();
        for _ in 0..10 * RATE / BUFFER {
            rig.deck
                .read(&rig.kernel, Audio::Stems(stems.slices()), &mut out);
        }
        fastest = fastest.min(started.elapsed());
        assert!(rig.deck.stretched() && out.iter().any(|&s| s != 0.0));
    }
    println!("10 s of four stems stretched at 1.08x: {fastest:?}, limit 500ms");
    assert!(fastest < Duration::from_millis(500), "{fastest:?}");
}

#[test]
#[cfg_attr(debug_assertions, ignore = "timing: run with --release")]
fn a_sinc_callback_costs_under_5_percent_of_its_budget() {
    const BUFFER: usize = 128;
    const CALLBACKS: u32 = 400;
    let budget_us = BUFFER as f64 * 1e6 / RATE as f64;
    let track = noise(30 * RATE, 4);
    let quarter: Vec<f32> = track.iter().map(|s| s * 0.25).collect();
    let stems = Stems([quarter.clone(), quarter.clone(), quarter.clone(), quarter]);
    let cases = [
        ("scratch", 1.06_f32),
        ("stems", 1.06),
        ("stems", 0.94),
        ("stems", -2.5),
        ("stems", 8.0),
    ];
    let mut out = vec![0.0; BUFFER * 2];
    for (kind, speed) in cases {
        let mut rig = Rig::new();
        rig.deck.load(track.len() as u64);
        let on_stems = kind == "stems";
        if on_stems {
            rig.switch_now(&stems);
        }
        let audio = || {
            if on_stems {
                Audio::Stems(stems.slices())
            } else {
                Audio::Track(&track)
            }
        };
        // Backwards starts near the end, so there is something to read.
        let from = if speed < 0.0 {
            (29 * RATE * 2) as u64
        } else {
            0
        };
        rig.deck.seek(from);
        rig.deck.set_speed(speed);
        for _ in 0..200 {
            rig.deck.read(&rig.kernel, audio(), &mut out);
        }

        let mut per_callback_us = f64::MAX;
        for _ in 0..RUNS {
            rig.deck.seek(from);
            rig.deck.read(&rig.kernel, audio(), &mut out);
            let started = Instant::now();
            for _ in 0..CALLBACKS {
                rig.deck.read(&rig.kernel, audio(), &mut out);
            }
            let each = started.elapsed().as_secs_f64() * 1e6 / f64::from(CALLBACKS);
            per_callback_us = per_callback_us.min(each);
        }
        assert!(out.iter().any(|&s| s != 0.0), "{kind} {speed}x is silent");
        println!(
            "{kind} {speed}x: {per_callback_us:.2} us per {BUFFER}-frame callback = {:.2} % of {budget_us:.0} us",
            100.0 * per_callback_us / budget_us
        );
        assert!(
            per_callback_us < 0.05 * budget_us,
            "{kind} {speed}x: {per_callback_us:.1} us per callback"
        );
    }
}
