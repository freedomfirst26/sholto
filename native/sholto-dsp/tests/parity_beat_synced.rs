//! `Effects/BeatSyncedEffectTests.cs`, `EchoFollowsDeckTempoTests.cs` (the sound; working out the deck's tempo stays in
//! C#), `BeatRepeatLiveBeatsTests.cs`, `PadFxChainTests.cs` and `ColorFilterStacksWithPadFxTests.cs`.

mod parity_support;

use parity_support::{BLOCK, Fx, RATE, SR, Unit, assert_places, left, noise, silence};
use sholto_dsp::fx::{DEFAULT_BPM, EffectKind};

const SYNCED: [&str; 5] = ["echo", "roll", "reverb", "flanger", "filtersweep"];
const ENABLED: u32 = 0;
const BEATS: u32 = 1;

/// Everything the control half tells the sound half, as text so that the five kinds compare alike.
fn settings(fx: &Fx) -> String {
    match &fx.unit {
        Unit::Echo(c, _) => format!("{:?}", c.settings()),
        Unit::Roll(c, _) => format!("{:?}", c.settings()),
        Unit::Reverb(c, _) => format!("{:?} {}", c.settings(), c.decay_seconds()),
        Unit::Flanger(c, _) => format!("{:?}", c.settings()),
        Unit::Sweep(c, _) => format!("{:?}", c.settings()),
        _ => panic!("not tempo synced"),
    }
}

fn with_beats(id: &str, beats: Option<f64>) -> String {
    let mut fx = Fx::new(id);
    // Fast enough that no length hits the end of a delay line, so a missing clamp would show.
    if id == "echo" || id == "roll" {
        fx.set_tempo(300.0);
    }
    if let Some(beats) = beats {
        fx.set(BEATS, beats);
    }
    settings(&fx)
}

#[test]
fn beats_start_at_the_default_and_clamp_to_the_effect_s_own_row() {
    for id in SYNCED {
        let row = Fx::params(id).iter().find(|p| p.id == BEATS).unwrap();
        assert_eq!(
            with_beats(id, None),
            with_beats(id, Some(row.default)),
            "{id}"
        );
        assert_eq!(
            with_beats(id, Some(row.max * 2.0)),
            with_beats(id, Some(row.max)),
            "{id}"
        );
        assert_eq!(
            with_beats(id, Some(row.min / 2.0)),
            with_beats(id, Some(row.min)),
            "{id}"
        );
    }
}

#[test]
fn an_unknown_tempo_plays_as_128() {
    assert_eq!(DEFAULT_BPM, 128.0);
    for id in SYNCED {
        let at = |bpm: f64| {
            let mut fx = Fx::new(id);
            fx.set(BEATS, 1.0);
            fx.set_tempo(90.0);
            fx.set_tempo(bpm);
            fx.set(ENABLED, 1.0);
            fx.run(&noise(1.0, 11), BLOCK)
        };
        let at_128 = at(128.0);
        assert!(at_128 != at(90.0), "{id}");
        assert!(at_128 == at(0.0), "{id} at 0");
        assert!(at_128 == at(f64::NAN), "{id} at NaN");
    }
}

#[test]
fn a_reset_switches_the_effect_off() {
    for id in SYNCED {
        let mut fx = Fx::new(id);
        fx.set(BEATS, 1.0);
        fx.set(ENABLED, 1.0);
        let input = noise(1.0, 11);
        assert!(fx.run(&input, BLOCK) != input, "{id}");
        fx.request_reset();
        fx.run(&silence(0.1), BLOCK);
        assert!(fx.run(&input, BLOCK) == input, "{id}");
    }
}

fn assert_echo_repeats_at(echo: &mut Fx, bpm: f64) {
    echo.run(&silence(0.5), BLOCK);
    let mut click = silence(1.0);
    click[0] = 1.0;
    click[1] = 1.0;
    let heard = left(&echo.run(&click, BLOCK));
    let first = (1..heard.len()).find(|&i| heard[i].abs() > 0.1).unwrap() as f64;
    let expected = 0.5 * 60.0 / bpm * f64::from(RATE);
    assert!(
        (expected - 1.0..=expected + 1.0).contains(&first),
        "{first} against {expected}"
    );
}

#[test]
fn the_echo_repeats_at_the_deck_s_tempo_and_follows_a_change() {
    const BPM: f64 = 174.0;
    let fresh = || {
        let mut echo = Fx::new("echo");
        echo.set_tempo(BPM);
        echo
    };

    let mut first_press = fresh();
    first_press.set(ENABLED, 1.0);
    assert_echo_repeats_at(&mut first_press, BPM);

    // The deck's speed is a float in C#, so the tempo it sends is the float widened.
    let mut held = fresh();
    held.set(ENABLED, 1.0);
    held.set_tempo(BPM * f64::from(1.08_f32));
    assert_echo_repeats_at(&mut held, BPM * 1.08);

    let mut again = fresh();
    again.set(ENABLED, 1.0);
    again.set(ENABLED, 0.0);
    again.set_tempo(BPM * f64::from(0.92_f32));
    again.set(ENABLED, 1.0);
    assert_echo_repeats_at(&mut again, BPM * 0.92);
}

#[test]
fn changing_beats_while_the_roll_is_held_repeats_at_the_new_length() {
    let mut roll = Fx::new("roll");
    let period =
        |beats: f64| (beats * (60.0 / DEFAULT_BPM) * f64::from(RATE)).round_ties_even() as usize;
    let mut next = 0_i64;
    let mut render = |fx: &mut Fx, count: usize| {
        let mut buffer: Vec<f32> = Vec::with_capacity(count * 2);
        for _ in 0..count {
            let v = next as f32 * 0.0001;
            next += 1;
            buffer.extend([v, v]);
        }
        fx.process(&mut buffer);
        left(&buffer)
    };
    roll.set(BEATS, 1.0);
    roll.set(ENABLED, 1.0);
    render(&mut roll, SR * 2);
    roll.set(BEATS, 0.25);
    let shorter = period(0.25);
    render(&mut roll, shorter * 2);
    let wet = render(&mut roll, shorter * 3);
    for i in shorter..wet.len() {
        assert_places(f64::from(wet[i - shorter]), f64::from(wet[i]), 3);
    }
}

#[test]
fn the_pad_effects_are_in_the_deck_chain_with_their_beat_ranges() {
    for (id, min, max, default) in [
        ("reverb", 1.0, 16.0, 4.0),
        ("flanger", 1.0, 32.0, 16.0),
        ("filtersweep", 1.0, 32.0, 8.0),
    ] {
        let beats = Fx::params(id).iter().find(|p| p.id == BEATS).unwrap();
        assert_eq!(
            (beats.min, beats.max, beats.default),
            (min, max, default),
            "{id}"
        );
    }
}

#[test]
fn the_color_filter_comes_after_every_pad_effect_in_the_deck_chain() {
    let ids: Vec<&str> = EffectKind::CHAIN.iter().map(|k| k.id()).collect();
    let at = |id: &str| ids.iter().position(|&i| i == id).unwrap();
    assert_eq!(at("filter"), ids.len() - 1);
    for fx in [
        "echo",
        "roll",
        "crush",
        "trans",
        "reverb",
        "flanger",
        "filtersweep",
    ] {
        assert!(at(fx) < at("filter"), "{fx}");
    }
    assert!(at("eq3") < at("echo"));
}

#[test]
fn a_low_pass_still_cuts_highs_while_crush_is_engaged() {
    let rms_at_8k = |filtered: bool| {
        let mut chain = Fx::deck_chain();
        for fx in &mut chain {
            match fx.unit {
                Unit::Crush(..) => fx.set(ENABLED, 1.0),
                Unit::Filter(..) if filtered => fx.set(0, f64::from(0.1_f32)),
                _ => {}
            }
        }
        let mut buffer: Vec<f32> = (0..SR)
            .flat_map(|i| {
                let v =
                    (0.5 * (std::f64::consts::TAU * 8000.0 * i as f64 / SR as f64).sin()) as f32;
                [v, v]
            })
            .collect();
        for fx in &mut chain {
            fx.process(&mut buffer);
        }
        let tail = &buffer[SR..];
        let sum: f64 = tail.iter().map(|&v| f64::from(v * v)).sum();
        (sum / tail.len() as f64).sqrt() as f32
    };
    let (with, without) = (rms_at_8k(true), rms_at_8k(false));
    assert!(with < without * 0.3, "{with} vs {without}");
}
