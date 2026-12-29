//! `EffectResetTests.cs`. The mixer's echo flag stays in C#; what it resets is checked here.

mod parity_support;

use parity_support::{Fx, SR, feed_chain, max_abs, quiet, stereo, tone};

const BLOCK: usize = 64;
const RAMP: usize = 240;
const SETTLED: usize = RAMP + BLOCK;
/// -90 dBFS.
const FLOOR: f32 = 3.1623e-5;

fn secs(s: f64) -> usize {
    (s * SR as f64) as usize
}

#[test]
fn a_reset_is_deferred_to_process_and_fades_without_a_step() {
    let (mut echo, mut twin) = (Fx::new("echo"), Fx::new("echo"));
    let (mut cursor, mut twin_cursor) = (0, 0);
    echo.set(0, 1.0);
    twin.set(0, 1.0);
    echo.feed(secs(1.0), tone, &mut cursor, BLOCK);
    twin.feed(secs(1.0), tone, &mut twin_cursor, BLOCK);
    echo.set(0, 0.0);
    twin.set(0, 0.0);
    echo.request_reset();
    let o = echo.feed(secs(0.5), quiet, &mut cursor, BLOCK);
    let t = twin.feed(secs(0.5), quiet, &mut twin_cursor, BLOCK);
    assert!(o[0] != 0.0, "the tail was cleared before the fade");
    for i in 0..RAMP {
        let bound = t[i * 2].abs() * (1.0 - i as f32 / RAMP as f32) + 1e-6;
        assert!(o[i * 2].abs() <= bound, "frame {i}: {} > {bound}", o[i * 2]);
        assert!(
            o[i * 2 + 1].abs() <= bound,
            "frame {i} R: {} > {bound}",
            o[i * 2 + 1]
        );
    }
    assert!(max_abs(&o[SETTLED * 2..]) < FLOOR);
}

#[test]
fn a_roll_reset_clears_the_captured_slice_and_disengages() {
    let mut roll = Fx::new("roll");
    let mut cursor = 0;
    roll.set(0, 1.0);
    roll.feed(secs(0.3), tone, &mut cursor, BLOCK);
    roll.request_reset();
    let silent = roll.feed(secs(0.5), quiet, &mut cursor, BLOCK);
    assert!(max_abs(&silent[SETTLED * 2..]) < FLOOR);
    let start = cursor;
    let out = roll.feed(secs(0.1), tone, &mut cursor, BLOCK);
    assert!(out == stereo(secs(0.1), start, tone));
}

#[test]
fn every_chain_effect_is_silent_after_a_reset() {
    for (id, value) in [("eq3", 0.0), ("filter", 0.1), ("echo", 1.0), ("roll", 1.0)] {
        let mut fx = Fx::new(id);
        fx.set(0, value);
        let mut cursor = 0;
        fx.feed(secs(0.3), tone, &mut cursor, BLOCK);
        fx.request_reset();
        let out = fx.feed(secs(0.2), quiet, &mut cursor, BLOCK);
        assert!(out[SETTLED * 2..].iter().all(|&v| v == 0.0), "{id}");
    }
}

#[test]
fn an_enable_after_the_request_survives_the_reset() {
    let mut echo = Fx::new("echo");
    echo.request_reset();
    echo.set(0, 1.0);
    let mut cursor = 0;
    let burst = |f: usize| if f < secs(0.05) { tone(f) } else { 0.0 };
    let out = echo.feed(secs(1.0), burst, &mut cursor, BLOCK);
    assert!(max_abs(&out[11250 * 2..13650 * 2]) > FLOOR);
}

#[test]
fn a_repeated_request_during_the_fade_out_is_absorbed() {
    let mut eq = Fx::new("eq3");
    let mut cursor = 0;
    eq.request_reset();
    eq.feed(100, tone, &mut cursor, BLOCK);
    eq.request_reset();
    let rest = secs(0.1);
    let start = cursor;
    let out = eq.feed(rest, tone, &mut cursor, BLOCK);
    let expected = stereo(rest, start, tone);
    // One fade out and one fade in only.
    let from = RAMP + RAMP + BLOCK - start;
    assert!(out[from * 2..] == expected[from * 2..]);
    assert!(out[out.len() - BLOCK * 2..] == expected[expected.len() - BLOCK * 2..]);
}

#[test]
fn a_request_during_the_fade_in_fades_out_without_a_jump() {
    let mut eq = Fx::new("eq3");
    let mut cursor = 0;
    eq.request_reset();
    let mut all = eq.feed(320, |_| 0.5, &mut cursor, BLOCK);
    eq.request_reset();
    all.extend(eq.feed(secs(0.1), |_| 0.5, &mut cursor, BLOCK));
    let limit = 0.5 / RAMP as f32 + 1e-6;
    for (i, (before, after)) in all.iter().zip(all.iter().skip(2)).enumerate() {
        assert!((after - before).abs() <= limit, "jump at sample {i}");
    }
    assert!(all[all.len() - BLOCK * 2..].iter().all(|&v| v == 0.5));
}

#[test]
fn a_request_before_the_first_process_is_applied() {
    let mut filter = Fx::new("filter");
    filter.request_reset();
    let mut cursor = 0;
    let n = secs(0.1);
    let out = filter.feed(n, tone, &mut cursor, BLOCK);
    let expected = stereo(n, 0, tone);
    assert!(out[out.len() - BLOCK * 2..] == expected[expected.len() - BLOCK * 2..]);
    assert!(max_abs(&out[..2]) < 1.0);
}

/// The C# test also prints what the reset costs; timing belongs to the speed pass.
#[test]
fn echo_and_roll_are_silent_after_a_hundred_resets() {
    let mut chain = [Fx::new("echo"), Fx::new("roll")];
    let mut cursor = 0;
    for _ in 0..100 {
        for fx in &mut chain {
            fx.set(0, 1.0);
        }
        feed_chain(&mut chain, secs(0.3), tone, &mut cursor, BLOCK);
        for fx in &mut chain {
            fx.request_reset();
        }
        for _ in 0..8 {
            let mut buf = [0.0_f32; BLOCK * 2];
            for fx in &mut chain {
                fx.process(&mut buf);
            }
        }
    }
    let out = feed_chain(&mut chain, secs(0.1), quiet, &mut cursor, BLOCK);
    assert_eq!(max_abs(&out), 0.0);
}

#[test]
fn a_reset_of_the_whole_chain_clears_echo_and_roll() {
    let mut chain = [
        Fx::new("eq3"),
        Fx::new("filter"),
        Fx::new("echo"),
        Fx::new("roll"),
    ];
    chain[2].set(0, 1.0);
    chain[3].set(0, 1.0);
    let mut cursor = 0;
    feed_chain(&mut chain, secs(0.5), tone, &mut cursor, BLOCK);
    for fx in &mut chain {
        fx.request_reset();
    }
    let silent = feed_chain(&mut chain, secs(0.5), quiet, &mut cursor, BLOCK);
    let peak = max_abs(&silent[SETTLED * 2..]);
    assert!(peak < FLOOR, "peak after reset {peak}");
    let start = cursor;
    let out = feed_chain(&mut chain, secs(0.1), tone, &mut cursor, BLOCK);
    let expected = stereo(secs(0.1), start, tone);
    for i in out.len() - BLOCK * 2..out.len() {
        assert!(
            (out[i] - expected[i]).abs() <= 1e-4,
            "sample {i}: {} against {}",
            out[i],
            expected[i]
        );
    }
}
