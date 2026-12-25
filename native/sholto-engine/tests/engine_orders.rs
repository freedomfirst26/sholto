//! Each order, at the engine's level.

mod engine_support;

use engine_support::*;
use sholto_engine::abi::*;

/// The limiter delays the output by 1.5 ms.
const LATENCY: usize = 72;

fn peak(samples: &[f32]) -> f32 {
    samples.iter().fold(0.0, |p, s| p.max(s.abs()))
}

#[test]
fn an_empty_engine_is_silent_and_publishes_empty_decks() {
    let engine = Engine::new();
    assert!(engine.render(512).iter().all(|&s| s == 0.0));
    let state = engine.state(0);
    assert_eq!(
        (state.position, state.playing, state.loaded, state.length),
        (0.0, false, 0, 0)
    );
}

#[test]
fn a_loaded_deck_is_silent_until_play_and_then_plays_with_headroom() {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.5));
    assert!(engine.render(512).iter().all(|&s| s == 0.0));
    assert_eq!(engine.state(0).position, 0.0);
    engine.play(0, true);
    let out = engine.render(512);
    let headroom = sh_engine_config::default().headroom_gain;
    assert_eq!(out[2 * LATENCY], 0.5 * headroom);
    assert_eq!(out[2 * LATENCY - 1], 0.0);
    let state = engine.state(0);
    assert_eq!(
        (state.position, state.playing, state.loaded),
        (1024.0, true, 1)
    );
    assert_eq!(engine.take_peak(0), 0.5 * headroom);
    engine.play(0, false);
    engine.render(512);
    assert_eq!(engine.state(0).position, 1024.0);
    assert!(engine.render(512).iter().all(|&s| s == 0.0));
}

#[test]
fn play_and_seek_on_an_empty_deck_do_nothing() {
    let engine = Engine::new();
    engine.play(0, true);
    engine.seek(0, 100);
    engine.render(64);
    assert_eq!(
        (engine.state(0).playing, engine.state(0).position),
        (false, 0.0)
    );
}

#[test]
fn a_seek_while_paused_is_reported_at_once_and_taken_on_a_frame() {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.1));
    engine.seek(0, 2001);
    engine.render(64);
    assert_eq!(engine.state(0).position, 2000.0);
    engine.seek(0, u64::MAX);
    engine.render(64);
    assert_eq!(engine.state(0).position, 95_998.0, "the last frame");
}

#[test]
fn the_end_of_a_track_stops_the_deck_and_is_reported_once() {
    let mut engine = Engine::new();
    engine.load(0, flat(100, 0.1));
    engine.play(0, true);
    engine.render(256);
    let ends: Vec<u32> = engine
        .events()
        .iter()
        .filter(|e| e.kind == SH_EV_END_OF_TRACK)
        .map(|e| e.deck)
        .collect();
    assert_eq!(ends, [0]);
    assert_eq!(
        (engine.state(0).playing, engine.state(0).position),
        (false, 200.0)
    );
    engine.render(256);
    assert!(engine.events().is_empty());
    // PLAY again, still at the end, ends again.
    engine.play(0, true);
    engine.render(256);
    assert_eq!(engine.events().len(), 1);
    assert!(!engine.state(0).playing);
}

/// A second of a flat track behind the beat gate, with what `order` sends first.
fn gated(order: impl FnOnce(&Engine)) -> Vec<f32> {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.3));
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_grid(e, 0, 1, 0.0, 0.5, NULL) });
    engine.effect(0, 5, 0, 1.0);
    order(&engine);
    engine.play(0, true);
    (0..10).flat_map(|_| engine.render(4800)).collect()
}

#[test]
fn the_beat_gate_follows_the_tempo_faders_speed() {
    let tempo = |speed: f32| {
        move |engine: &Engine| {
            // SAFETY: a live handle.
            engine.order(|e| unsafe { sh_deck_set_tempo_speed(e, 0, speed, NULL) });
        }
    };
    let plain = gated(|_| {});
    assert!(gated(tempo(1.0)) == plain, "1 is the default");
    assert!(gated(tempo(f32::NAN)) == plain, "a not-a-number is ignored");
    assert!(gated(tempo(2.0)) != plain);
}

#[test]
fn speed_moves_the_playhead_and_key_lock_takes_the_stretch_path() {
    let mut engine = Engine::new();
    engine.load(0, saw(48_000, 0.3));
    engine.speed(0, 2.0);
    engine.play(0, true);
    engine.render(480);
    assert_eq!(engine.state(0).position, 1920.0);
    assert!(!engine.state(0).stretched);
    engine.key_lock(0, true);
    engine.speed(0, 1.5);
    engine.render(480);
    engine.render(480);
    assert!(engine.state(0).stretched);
}

#[test]
fn loading_starts_over_at_unity_speed_and_releases_the_old_track() {
    let mut engine = Engine::new();
    let first = engine.load(0, flat(48_000, 0.1));
    engine.speed(0, 2.0);
    engine.play(0, true);
    engine.render(64);
    assert!(engine.released().is_empty(), "the deck still reads it");
    engine.load(0, flat(48_000, 0.2));
    engine.render(64);
    assert_eq!(engine.released(), [first]);
    assert_eq!(
        (engine.state(0).playing, engine.state(0).position),
        (false, 0.0)
    );
    engine.play(0, true);
    engine.render(64);
    assert_eq!(engine.state(0).position, 128.0);
}

#[test]
fn unload_releases_everything() {
    let mut engine = Engine::new();
    let track = engine.load(0, flat(480, 0.1));
    let stem = flat(480, 0.1);
    let stems = engine.stems(0, [stem; 4], true);
    engine.render(64);
    assert_eq!(
        engine.released(),
        [track],
        "the stems took over from the track"
    );
    assert_eq!(engine.state(0).loaded, 2);
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_unload(e, 0, NULL) });
    engine.render(64);
    assert_eq!(engine.released(), stems);
    assert_eq!((engine.state(0).loaded, engine.state(0).length), (0, 0));
}

#[test]
fn a_handover_keeps_the_playhead_playing_or_paused() {
    for paused in [false, true] {
        let mut engine = Engine::new();
        engine.load(0, flat(48_000, 0.1));
        engine.play(0, true);
        engine.render(100);
        if paused {
            engine.play(0, false);
        }
        engine.stems(0, [flat(48_000, 0.05); 4], paused);
        engine.render(100);
        let expected = if paused { 200.0 } else { 400.0 };
        assert_eq!(engine.state(0).position, expected, "paused: {paused}");
        assert_eq!(engine.state(0).length, 96_000);
    }
}

#[test]
fn stem_gains_loops_and_their_order() {
    let mut engine = Engine::new();
    let part = flat(48_000, 0.1);
    engine.stems(0, [part; 4], true);
    engine.play(0, true);
    for stem in 0..3 {
        // SAFETY: a live handle.
        engine.order(|e| unsafe { sh_deck_set_stem_gain(e, 0, stem, 0.0, NULL) });
    }
    let out = engine.render(512);
    let headroom = sh_engine_config::default().headroom_gain;
    assert_eq!(out[2 * 500], 0.1 * headroom);
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_loop(e, 0, 1, 1024, 2048, NULL) });
    engine.render(4096);
    let position = engine.state(0).position;
    assert!((1024.0..2048.0).contains(&position), "{position}");
}

#[test]
fn a_loop_on_a_track_deck_is_ignored() {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.1));
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_loop(e, 0, 1, 0, 512, NULL) });
    engine.play(0, true);
    engine.render(1024);
    assert_eq!(engine.state(0).position, 2048.0);
}

#[test]
fn a_fader_down_deck_reports_no_peak_and_cue_reaches_the_headphones_only() {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.5));
    engine.gain(0, 0.0);
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_cue(e, 0, 1, NULL) });
    engine.play(0, true);
    let mut out = vec![0.0; 512 * 4];
    engine.render_into(&mut out, 4);
    let master: Vec<f32> = out.chunks(4).flat_map(|f| [f[0], f[1]]).collect();
    let cue: Vec<f32> = out.chunks(4).flat_map(|f| [f[2], f[3]]).collect();
    assert_eq!(peak(&master), 0.0);
    assert!(peak(&cue) > 0.2);
    assert_eq!(engine.take_peak(0), 0.0);
}

#[test]
fn master_cue_and_the_mix_knob_set_what_the_headphones_hear() {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.5));
    engine.play(0, true);
    let cue = |engine: &Engine| {
        let mut out = vec![0.0; 512 * 4];
        engine.render_into(&mut out, 4);
        out[4 * 500 + 2]
    };
    assert_eq!(cue(&engine), 0.0);
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_bus_set_master_cue(e, 1, NULL) });
    assert!(cue(&engine) > 0.2);
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_bus_set_headphone_mix(e, 1, 1.0, 0.0, NULL) });
    cue(&engine);
    assert_eq!(cue(&engine), 0.0);
}

#[test]
fn effects_reach_the_sound_and_a_reset_switches_them_off() {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.5));
    engine.play(0, true);
    // Kill all three EQ bands.
    for band in 0..3 {
        engine.effect(0, 1, band, 0.0);
    }
    // The gains take about 46 ms to fall by a factor of e.
    for _ in 0..3 {
        engine.render(4800);
    }
    assert!(peak(&engine.render(480)) < 0.01);
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_reset_effect(e, 0, SH_ALL_EFFECTS, NULL) });
    // The reset clears signal state, not the knobs.
    engine.render(4800);
    assert!(peak(&engine.render(480)) < 0.01);
    for band in 0..3 {
        engine.effect(0, 1, band, 1.0);
    }
    // A mix of 0 is dry.
    engine.effect(0, 1, 100, 0.0);
    engine.render(4800);
    assert!(peak(&engine.render(480)) > 0.2);
}

/// The frame, counted from a pause after 4800 frames of sound, where the echo's first repeat ends.
fn echo_tail_end(enable_before_tempo: bool) -> usize {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.3));
    let tempo = |engine: &Engine| {
        // SAFETY: a live handle.
        engine.order(|e| unsafe { sh_deck_set_effect_tempo(e, 0, 240.0, NULL) });
    };
    if enable_before_tempo {
        engine.effect(0, 2, 0, 1.0);
        tempo(&engine);
    } else {
        tempo(&engine);
        engine.effect(0, 2, 0, 1.0);
    }
    engine.play(0, true);
    engine.render(4800);
    engine.play(0, false);
    // Stops short of the second repeat.
    let mut tail = engine.render(3500);
    tail.extend(engine.render(3500));
    let left: Vec<f32> = tail.chunks(2).map(|frame| frame[0]).collect();
    left.iter()
        .rposition(|&s| s != 0.0)
        .map_or(0, |last| last + 1)
}

#[test]
fn a_paused_deck_rings_on_at_the_tempo_given_before_or_after_the_echo() {
    // Half a beat at 240 BPM is 6000 frames: the first repeat of 4800 frames of sound ends at 10800, which is 6000
    // frames after the pause, plus the limiter's delay.
    assert_eq!(echo_tail_end(false), 6000 + LATENCY);
    assert_eq!(echo_tail_end(true), 6000 + LATENCY);
}

#[test]
fn bus_orders_are_applied_and_timing_is_published() {
    let engine = Engine::new();
    let mut seq = 0;
    // SAFETY: a live handle and a live local.
    let code = unsafe { sh_bus_set_master_cue(engine.handle, 1, &mut seq) };
    assert_eq!(code, SH_OK);
    engine.render(480);
    let state = engine.engine_state();
    assert_eq!(state.applied_seq, seq);
    assert_eq!(state.deadline_micros, 10_000);
    assert_eq!(state.orders_dropped, 0);
}

#[test]
fn the_tap_records_the_master_bus() {
    let mut engine = Engine::new();
    engine.load(0, flat(48_000, 0.5));
    engine.play(0, true);
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_tap_arm(e, 1, NULL) });
    let out = engine.render(256);
    let mut recorded = vec![0.0; 512];
    let mut frames = 0;
    // SAFETY: a live handle, room for 256 frames and a live local.
    let code = unsafe { sh_tap_read(engine.handle, recorded.as_mut_ptr(), 256, &mut frames) };
    assert_eq!((code, frames), (SH_OK, 256));
    assert_eq!(recorded, out);
}

#[test]
fn an_option_out_of_range_is_refused_at_create() {
    let mut config = sh_engine_config::default();
    config.options.varispeed_max_speed = f64::NAN;
    let mut engine = std::ptr::null_mut();
    // SAFETY: both pointers are to live locals.
    let code = unsafe { sh_engine_create(&config, &mut engine) };
    assert_eq!(code, SH_ERR_ARG);
    assert!(engine.is_null());
}
