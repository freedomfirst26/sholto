//! Twins of `Effects/DeckMixerTempoEffectTests.cs` and `Effects/EchoFollowsDeckTempoTests.cs`.

mod engine_support;
mod parity_support;

use engine_support::*;
use parity_support::*;
use sholto_dsp::fx::{EffectKind, EffectSettings};
use sholto_engine::abi::*;
use sholto_engine::control::EffectControls;

/// `DeckMixer.DefaultBpm * 1.5`.
const PUSHED_BPM: f64 = 128.0 * 1.5;

#[test]
fn a_tempo_push_gives_new_settings_to_every_tempo_synced_effect() {
    let mut controls = EffectControls::new(&sh_engine_config::default());
    controls.param(EffectKind::Echo, 0, 1.0);

    let pushed = controls.tempo(PUSHED_BPM);

    let [
        Some(EffectSettings::Echo(echo)),
        Some(EffectSettings::Roll(_)),
        Some(EffectSettings::Reverb(_)),
        Some(EffectSettings::Flanger(flanger)),
        Some(EffectSettings::FilterSweep(_)),
    ] = pushed
    else {
        panic!("not all five: {pushed:?}");
    };
    // Half a beat at 192 BPM.
    assert_eq!(echo.delay_samples, 7500);
    let beats = EffectKind::Flanger.params()[1].default;
    assert_places(
        beats * 60.0 / PUSHED_BPM,
        1.0 / (flanger.phase_step * RATE as f64),
        9,
    );
}

/// One second of noise through one effect, with the tempo pushed after it is switched on, or not at all.
fn through(effect: u32, bpm: Option<f64>) -> Vec<f32> {
    let mut engine = Engine::new();
    engine.load(0, noise(RATE * 2, 5, 0.4));
    engine.effect(0, effect, 0, 1.0);
    if let Some(bpm) = bpm {
        set_effect_tempo(&engine, 0, bpm);
    }
    engine.play(0, true);
    render_blocks(&engine, 2, RATE, 4800)
}

#[test]
fn a_tempo_push_is_heard_in_every_tempo_synced_effect() {
    for (name, effect) in [
        ("echo", 2),
        ("roll", 3),
        ("reverb", 6),
        ("flanger", 7),
        ("filter sweep", 8),
    ] {
        assert!(
            through(effect, Some(PUSHED_BPM)) != through(effect, None),
            "{name}"
        );
    }
}

const TRACK_BPM: f64 = 174.0;
const DEFAULT_BEATS: f64 = 0.5;
const ECHO: u32 = 2;

fn echo(engine: &Engine, on: bool) {
    engine.effect(0, ECHO, 0, if on { 1.0 } else { 0.0 });
}

/// Half a second of silence, one click, then silence: the distance from the click to its first repeat, in frames.
fn first_repeat(press: impl FnOnce(&Engine)) -> usize {
    let click_at = RATE / 2;
    let mut track = vec![0.0_f32; RATE * 2 * 2];
    track[click_at * 2] = 1.0;
    track[click_at * 2 + 1] = 1.0;
    let mut engine = Engine::with(transparent());
    engine.load(0, leak(track));
    set_effect_tempo(&engine, 0, TRACK_BPM);
    press(&engine);
    engine.play(0, true);
    let heard = channel(&render_blocks(&engine, 2, click_at + RATE, 4800), 2, 0);
    heard[click_at + 1..]
        .iter()
        .position(|s| s.abs() > 0.1)
        .expect("no repeat")
        + 1
}

fn assert_repeats_at(frames: usize, bpm: f64) {
    let expected = DEFAULT_BEATS * 60.0 / bpm * RATE as f64;
    assert!(
        (expected - 1.0..=expected + 1.0).contains(&(frames as f64)),
        "{frames} frames, expected {expected}"
    );
}

#[test]
fn the_first_press_echoes_at_the_tracks_tempo_not_at_the_default() {
    assert_repeats_at(first_repeat(|engine| echo(engine, true)), TRACK_BPM);
}

#[test]
fn a_tempo_change_while_the_pad_is_held_moves_the_repeats_with_it() {
    let frames = first_repeat(|engine| {
        echo(engine, true);
        set_effect_tempo(engine, 0, TRACK_BPM * f64::from(1.08_f32));
    });
    assert_repeats_at(frames, TRACK_BPM * f64::from(1.08_f32));
}

#[test]
fn a_press_after_a_tempo_change_uses_the_new_tempo_not_the_last_presses() {
    let frames = first_repeat(|engine| {
        echo(engine, true);
        echo(engine, false);
        set_effect_tempo(engine, 0, TRACK_BPM * f64::from(0.92_f32));
        echo(engine, true);
    });
    assert_repeats_at(frames, TRACK_BPM * f64::from(0.92_f32));
}
