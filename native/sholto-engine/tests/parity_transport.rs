//! Transport, handover, buffers, stem gains and the end of a track: twins of `Pooling/HandoverFeedTests.cs`,
//! `Pooling/PooledDeckLoadTests.cs`, `Stems/StemControlBeforeStemsTests.cs` and the end-of-track test of
//! `KeyLockProviderTests.cs`.

mod engine_support;
mod parity_support;

use engine_support::*;
use parity_support::*;
use sholto_engine::abi::*;

fn silent(samples: usize) -> &'static [f32] {
    leak(vec![0.0; samples])
}

#[test]
fn the_stems_take_over_a_playing_deck_at_the_exact_sample_with_no_gap_or_fade() {
    for now in [false, true] {
        let mut engine = Engine::with(transparent());
        let track = leak(ramp977(RATE * 2));
        let quiet = silent(RATE * 2);
        engine.load(0, track);
        engine.play(0, true);
        let mut output = engine.render(500);

        engine.stems(0, [track, quiet, quiet, quiet], now);
        output.extend(engine.render(1500));

        assert!(output == ramp977(4000), "now: {now}");
        assert_eq!(engine.state(0).loaded, 2, "now: {now}");
    }
}

#[test]
fn until_the_sound_side_takes_the_order_the_track_keeps_playing() {
    let mut engine = Engine::new();
    let track = engine.load(0, flat(RATE, 0.1));
    engine.play(0, true);
    engine.render(500);

    engine.stems(0, [flat(RATE, 0.1); 4], false);

    assert_eq!(engine.state(0).loaded, 1);
    assert!(engine.released().is_empty());
    engine.render(64);
    assert_eq!(engine.state(0).loaded, 2);
    assert_eq!(engine.released(), [track]);
}

#[test]
fn a_paused_deck_switches_to_stems_at_once() {
    let mut engine = Engine::new();
    let track = engine.load(0, flat(RATE, 0.1));
    engine.play(0, true);
    engine.render(500);
    engine.play(0, false);
    engine.render(64);

    engine.stems(0, [flat(RATE, 0.1); 4], false);
    engine.render(64);

    let state = engine.state(0);
    assert_eq!((state.loaded, state.position), (2, 1000.0));
    assert_eq!(engine.released(), [track]);
}

#[test]
fn a_track_cut_from_a_larger_buffer_plays_only_its_own_length() {
    let mut engine = Engine::new();
    engine.load(0, flat(RATE * 2, 0.1));
    let larger = flat(RATE * 2, 0.1);

    engine.load(0, &larger[..RATE * 2]);
    engine.render(64);

    assert_eq!(engine.state(0).length, (RATE * 2) as u64);
}

#[test]
fn unloading_hands_the_track_and_its_stems_back() {
    let mut engine = Engine::new();
    let track = engine.load(0, flat(RATE, 0.1));
    let stem = flat(RATE, 0.1);
    let stems = engine.stems(0, [stem; 4], false);

    unload(&engine, 0);
    engine.render(64);

    let mut released = engine.released();
    released.sort_unstable();
    assert_eq!(released, [track, stems[0], stems[1], stems[2], stems[3]]);
}

/// A drums-only track: a level of 1 on the drums and silence elsewhere. `before` runs between the load of the track
/// and the arrival of the stems. Returns sample 10 of what is heard.
fn heard_on_arrival(before: impl FnOnce(&mut Engine)) -> f32 {
    let mut engine = Engine::with(transparent());
    engine.load(0, silent(512));
    before(&mut engine);
    let quiet = silent(512);
    engine.stems(0, [flat(256, 1.0), quiet, quiet, quiet], true);
    engine.play(0, true);
    engine.render(32)[10]
}

#[test]
fn a_stem_muted_before_the_stems_arrive_is_silent_when_they_do() {
    let heard = heard_on_arrival(|engine| set_stem_gain(engine, 0, 0, 0.0));
    assert_places(0.0, f64::from(heard), 5);
}

#[test]
fn a_mute_taken_back_before_the_stems_arrive_leaves_them_whole() {
    let heard = heard_on_arrival(|engine| {
        set_stem_gain(engine, 0, 0, 0.0);
        set_stem_gain(engine, 0, 0, 1.0);
    });
    assert!(heard > 0.1, "{heard}");
}

#[test]
fn a_new_track_forgets_the_stem_gains_of_the_last_one() {
    let heard = heard_on_arrival(|engine| {
        set_stem_gain(engine, 0, 0, 0.0);
        engine.load(0, silent(512));
    });
    assert!(heard > 0.1, "{heard}");
}

#[test]
fn the_end_of_a_track_while_stretched_is_a_short_block_one_event_and_a_stopped_deck() {
    let mut engine = Engine::with(transparent());
    engine.load(0, sine(10_000, 1000.0, 0.5));
    engine.key_lock(0, true);
    engine.speed(0, 1.05);
    engine.seek(0, (10_000 - 100) * 2);
    engine.play(0, true);

    let first = engine.render(960);

    let ends = |engine: &Engine| {
        engine
            .events()
            .iter()
            .filter(|e| e.kind == SH_EV_END_OF_TRACK)
            .count()
    };
    let sounding = first.iter().rposition(|&s| s != 0.0).map_or(0, |i| i + 1);
    assert!((2..=first.len() - 2).contains(&sounding), "{sounding}");
    assert_eq!(ends(&engine), 1);
    assert!(!engine.state(0).playing);
    assert!(engine.render(960).iter().all(|&s| s == 0.0));
    assert_eq!(ends(&engine), 0);
}
