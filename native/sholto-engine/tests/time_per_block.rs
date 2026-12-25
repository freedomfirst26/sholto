//! Bounded work per block (plan section 5): four decks with every effect on must render a 128-frame block in well
//! under its time on the sound card.
//!
//! Release builds only, because an unoptimised build measures nothing the app will do:
//! `cargo test --release -p sholto-engine --test time_per_block --test time_denormals`.
//!
//! A shared build machine can stop the test thread for milliseconds. The scenario is therefore played several times,
//! each on a fresh engine, and a block's time is its fastest of those plays: the work is the same every time, an
//! interruption is not.

mod engine_support;

use std::time::{Duration, Instant};

use engine_support::*;
use sholto_engine::abi::*;

const DECKS: u32 = 4;
const FRAMES: usize = 128;
const CHANNELS: usize = 4;
/// About four seconds of sound.
const BLOCKS: usize = 1500;
const PLAYS: usize = 5;
/// 128 frames at 48000 Hz.
const BUDGET: Duration = Duration::from_nanos(2_666_667);
/// The plan's limit: 20% of the budget.
const LIMIT: Duration = Duration::from_nanos(BUDGET.as_nanos() as u64 / 5);

/// Chain positions.
const TRIM: u32 = 0;
const EQ3: u32 = 1;
const ECHO: u32 = 2;
const TRANS: u32 = 5;
const FILTER: u32 = 9;

fn busy_engine(track: &'static [f32], stem: &'static [f32]) -> Engine {
    let mut engine = Engine::with(sh_engine_config {
        deck_count: DECKS,
        ..Default::default()
    });
    for deck in 0..DECKS {
        engine.load(deck, track);
        // Half the decks on stems, so four streams are mixed there.
        if deck % 2 == 1 {
            engine.stems(deck, [stem; 4], true);
        }
        // SAFETY: a live handle, in each call below.
        engine.order(|e| unsafe { sh_deck_set_cue(e, deck, 1, NULL) });
        // SAFETY: as above.
        engine.order(|e| unsafe { sh_deck_set_effect_tempo(e, deck, 128.0, NULL) });
        // SAFETY: as above.
        engine.order(|e| unsafe { sh_deck_set_grid(e, deck, 1, 0.0, 60.0 / 128.0, NULL) });
        engine.effect(deck, TRIM, 1, 0.7);
        for band in 0..3 {
            engine.effect(deck, EQ3, band, 1.3);
        }
        // Echo to filter sweep are switched on by parameter 0; the trans gate is one of them.
        for effect in ECHO..FILTER {
            engine.effect(deck, effect, 0, 1.0);
            // Below 1, every effect also blends with what went into it.
            engine.effect(deck, effect, 100, if effect == TRANS { 0.8 } else { 0.5 });
        }
        engine.effect(deck, FILTER, 0, 0.25);
        // The costly path: a changed speed with key lock on.
        engine.speed(deck, 1.04 + deck as f32 * 0.01);
        engine.key_lock(deck, true);
        engine.play(deck, true);
    }
    engine
}

#[test]
#[cfg_attr(debug_assertions, ignore = "timing: run with --release")]
fn four_decks_with_every_effect_stay_inside_the_block_budget() {
    let track = saw(48_000 * 12, 0.4);
    let stem = saw(48_000 * 12, 0.2);
    let mut fastest = vec![Duration::MAX; BLOCKS];
    let mut out = vec![0.0_f32; FRAMES * CHANNELS];
    for _ in 0..PLAYS {
        let engine = busy_engine(track, stem);
        let mut loudest = 0.0_f32;
        for best in &mut fastest {
            let started = Instant::now();
            engine.render_into(&mut out, CHANNELS as u32);
            *best = (*best).min(started.elapsed());
            loudest = out.iter().fold(loudest, |peak, s| peak.max(s.abs()));
        }
        // The blocks timed were real ones: sound came out, and every deck was still playing and stretched.
        assert!(loudest > 0.01, "silence: {loudest}");
        for deck in 0..DECKS {
            let state = engine.state(deck);
            assert!(state.playing && state.stretched, "deck {deck}: {state:?}");
        }
    }

    let worst = fastest.iter().copied().max().unwrap_or_default();
    let mut sorted = fastest.clone();
    sorted.sort_unstable();
    let median = sorted[BLOCKS / 2];
    println!(
        "time per block: median {median:?}, worst {worst:?}, limit {LIMIT:?}, budget {BUDGET:?}"
    );
    assert!(worst < LIMIT, "worst block {worst:?}, limit {LIMIT:?}");
}
