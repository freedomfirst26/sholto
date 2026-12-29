//! Output routing, meters and allocation: the live-turn tests of `Headphones/HeadphoneMixTests.cs`,
//! `GainStaging/RouterAllocationTests.cs` and the post-fader meter.

mod engine_support;
#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod parity_support;

use engine_support::*;
use parity_support::*;

const MASTER_TONE: f64 = 440.0;
const CUE_TONE: f64 = 1000.0;
/// dBFS below which a side counts as silent.
const SILENT: f64 = -90.0;
/// Whole cycles of both tones.
const FRAMES: usize = 4800;

/// Deck 1 plays 440 Hz on the master only; deck 2 plays 1 kHz on the cue only (cued, fader down).
fn two_tones(master_cue: bool, mix: Option<(f32, f32)>) -> Engine {
    let mut engine = Engine::with(transparent());
    for (deck, hz) in [(0, MASTER_TONE), (1, CUE_TONE)] {
        engine.load(deck, sine(RATE, hz, 0.5));
        engine.play(deck, true);
    }
    engine.gain(1, 0.0);
    set_cue(&engine, 1);
    set_master_cue(&engine, master_cue);
    set_headphone_mix(&engine, mix);
    engine
}

/// One buffer: the level of each tone in the left headphone channel.
fn phones(engine: &Engine) -> (f64, f64) {
    let buffer = render_blocks(engine, 4, FRAMES, FRAMES);
    (
        dbfs(&buffer, 4, 2, MASTER_TONE),
        dbfs(&buffer, 4, 2, CUE_TONE),
    )
}

fn assert_full_level(db: f64) {
    assert!((-6.1..=-5.9).contains(&db), "{db} dBFS");
}

#[test]
fn the_first_turn_takes_the_master_off_the_cue_end_with_master_cue_on() {
    let engine = two_tones(true, None);
    assert_full_level(phones(&engine).0);

    set_headphone_mix(&engine, Some((1.0, 0.0)));
    let (master, cue) = phones(&engine);
    assert!(master < SILENT, "{master} dBFS");
    assert_full_level(cue);

    // MASTER CUE is still on: without a knob position the master is back.
    set_headphone_mix(&engine, None);
    assert_full_level(phones(&engine).0);
}

#[test]
fn a_turn_reaches_the_phones_on_the_next_buffer() {
    let engine = two_tones(false, Some((1.0, 0.0)));
    let (master, _) = phones(&engine);
    assert!(master < SILENT, "{master} dBFS");

    set_headphone_mix(&engine, Some((0.0, 1.0)));
    let (master, cue) = phones(&engine);
    assert!(cue < SILENT, "{cue} dBFS");
    assert_full_level(master);
}

#[test]
fn rendering_two_cued_decks_on_two_or_four_channels_allocates_nothing() {
    for channels in [2_usize, 4] {
        for frames in [513, 960] {
            let mut engine = Engine::new();
            for (deck, hz) in [(0, MASTER_TONE), (1, CUE_TONE)] {
                engine.load(deck, sine(RATE, hz, 0.9));
                engine.play(deck, true);
                set_cue(&engine, deck);
            }
            set_master_cue(&engine, true);
            set_headphone_mix(&engine, Some((1.0, 1.0)));
            let mut out = vec![0.0; frames * channels];
            for _ in 0..50 {
                no_alloc::run(|| engine.render_into(&mut out, channels as u32));
            }
        }
    }
}

#[test]
fn the_meter_holds_the_largest_post_fader_peak_until_it_is_taken() {
    let mut engine = Engine::with(transparent());
    engine.load(0, flat(RATE, 0.5));
    engine.play(0, true);
    engine.render(64);
    engine.gain(0, 0.25);
    engine.render(64);
    assert_eq!(engine.take_peak(0), 0.5);
    engine.render(64);
    assert_eq!(engine.take_peak(0), 0.125);
    assert_eq!(engine.take_peak(1), 0.0, "an empty deck");
}
