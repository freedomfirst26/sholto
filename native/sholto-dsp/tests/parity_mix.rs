//! `EffectMixTests.cs`: the Mix blend on the four effects of the plain chain.

mod parity_support;

use parity_support::{Fx, SR, max_abs, max_diff, max_step, quiet, stereo, tone};
use sholto_dsp::fx::{MIX_PARAM_ID, ParamCurve};

const BLOCK: usize = 64;
const RAMP: usize = 240;
const SETTLED: usize = RAMP + BLOCK;
/// -90 dBFS.
const FLOOR: f32 = 3.1623e-5;
const EFFECTS: [&str; 4] = ["eq3", "filter", "echo", "roll"];

fn secs(s: f64) -> usize {
    (s * SR as f64) as usize
}

/// A chain effect set up so that it audibly changes a tone, after half a second of it.
fn primed(id: &str) -> (Fx, usize) {
    let mut fx = Fx::new(id);
    match id {
        "echo" | "roll" => fx.set(0, 1.0),
        "eq3" => fx.set(0, 0.0),
        _ => fx.set(0, 0.1),
    }
    let mut cursor = 0;
    fx.feed(secs(0.5), tone, &mut cursor, BLOCK);
    (fx, cursor)
}

fn dry(count: usize, start: usize) -> Vec<f32> {
    stereo(count, start, tone)
}

#[test]
fn the_mix_param_id_sets_only_the_mix_on_every_effect() {
    for id in EFFECTS {
        let rows: Vec<_> = Fx::params(id)
            .iter()
            .filter(|p| p.id == MIX_PARAM_ID)
            .collect();
        let [row] = rows[..] else {
            panic!("{id}: {} mix rows", rows.len());
        };
        assert_eq!(
            (row.name, row.min, row.max, row.default),
            ("Mix", 0.0, 1.0, 1.0),
            "{id}"
        );
        assert!(matches!(row.curve, ParamCurve::Linear), "{id}");
        let mut fx = Fx::new(id);
        fx.set(MIX_PARAM_ID, 0.25);
        let mut cursor = 0;
        let out = fx.feed(secs(0.3), tone, &mut cursor, BLOCK);
        assert!(out == dry(secs(0.3), 0), "{id}");
    }
}

#[test]
fn a_mix_of_one_is_bit_identical_to_an_untouched_twin() {
    for id in EFFECTS {
        let ((mut a, mut ca), (mut b, mut cb)) = (primed(id), primed(id));
        b.set(MIX_PARAM_ID, 1.0);
        let (n, start) = (secs(1.0), ca);
        let oa = a.feed(n, tone, &mut ca, BLOCK);
        let ob = b.feed(n, tone, &mut cb, BLOCK);
        assert!(oa == ob, "{id}");
        assert!(
            max_diff(&oa, &dry(n, start)) > 0.01,
            "{id}: effect was a no-op"
        );
    }
}

#[test]
fn a_settled_mix_of_zero_is_an_exact_bypass_and_resumes_without_a_jump() {
    for id in EFFECTS {
        let ((mut a, mut ca), (mut twin, mut ct)) = (primed(id), primed(id));
        let n = secs(0.1);
        a.set(MIX_PARAM_ID, 0.0);
        a.feed(n, tone, &mut ca, BLOCK);
        twin.feed(n, tone, &mut ct, BLOCK);
        let start = ca;
        let bypass = a.feed(n, tone, &mut ca, BLOCK);
        assert!(bypass == dry(n, start), "{id}");
        twin.feed(n, tone, &mut ct, BLOCK);
        a.set(MIX_PARAM_ID, 1.0);
        let start = ca;
        let resumed = a.feed(n, tone, &mut ca, BLOCK);
        let wet = twin.feed(n, tone, &mut ct, BLOCK);
        let dry = dry(n, start);
        assert!(max_diff(&wet, &dry) > 0.01, "{id}: effect was a no-op");
        let bound = max_step(&wet).max(max_step(&dry)) + 4.0 * 0.5 / RAMP as f32 + 1e-4;
        assert!(
            max_step(&resumed) <= bound,
            "{id}: resume step {} > {bound}",
            max_step(&resumed)
        );
    }
}

#[test]
fn the_mix_param_clamps_and_ignores_not_a_number() {
    for id in EFFECTS {
        let ((mut a, mut ca), (mut twin, mut ct)) = (primed(id), primed(id));
        let n = secs(0.3);
        a.set(MIX_PARAM_ID, 1.5);
        let wet = twin.feed(n, tone, &mut ct, BLOCK);
        assert!(wet == a.feed(n, tone, &mut ca, BLOCK), "{id} at 1.5");
        a.set(MIX_PARAM_ID, -0.2);
        let start = ca;
        let out = a.feed(n, tone, &mut ca, BLOCK);
        assert!(
            out[SETTLED * 2..] == dry(n - SETTLED, start + SETTLED),
            "{id} at -0.2"
        );
        a.set(MIX_PARAM_ID, 0.0);
        a.set(MIX_PARAM_ID, f64::NAN);
        let start = ca;
        let out = a.feed(n, tone, &mut ca, BLOCK);
        assert!(
            out[SETTLED * 2..] == dry(n - SETTLED, start + SETTLED),
            "{id} at NaN"
        );
    }
}

#[test]
fn a_mix_sweep_has_no_step_beyond_the_derived_bound() {
    for id in EFFECTS {
        let ((mut a, mut ca), (mut w, mut cw)) = (primed(id), primed(id));
        const BLOCKS: usize = 37;
        let start = ca;
        let (mut swept, mut wet) = (Vec::new(), Vec::new());
        for k in 0..BLOCKS {
            a.set(MIX_PARAM_ID, (1.0 - 2.0 * k as f64 / BLOCKS as f64).abs());
            swept.extend(a.feed(BLOCK, tone, &mut ca, BLOCK));
            wet.extend(w.feed(BLOCK, tone, &mut cw, BLOCK));
        }
        a.set(MIX_PARAM_ID, 1.0);
        swept.extend(a.feed(secs(0.1), tone, &mut ca, BLOCK));
        wet.extend(w.feed(secs(0.1), tone, &mut cw, BLOCK));
        let dry = dry(swept.len() / 2, start);
        let bound = max_step(&wet).max(max_step(&dry)) + max_diff(&wet, &dry) / RAMP as f32 + 1e-4;
        assert!(max_diff(&wet, &dry) > 0.01, "{id}: effect was a no-op");
        assert!(
            max_step(&swept) <= bound,
            "{id}: step {} > bound {bound}",
            max_step(&swept)
        );
    }
}

#[test]
fn the_echo_tail_survives_a_mix_of_zero_and_back() {
    let (mut a, mut b) = (Fx::new("echo"), Fx::new("echo"));
    a.set(0, 1.0);
    b.set(0, 1.0);
    let (mut ca, mut cb) = (0, 0);
    a.feed(secs(1.0), tone, &mut ca, BLOCK);
    b.feed(secs(1.0), tone, &mut cb, BLOCK);
    a.set(0, 0.0);
    b.set(0, 0.0);
    a.set(MIX_PARAM_ID, 0.0);
    let silent = a.feed(secs(0.1), quiet, &mut ca, BLOCK);
    assert!(max_abs(&silent[SETTLED * 2..]) < FLOOR);
    a.set(MIX_PARAM_ID, 1.0);
    let oa = a.feed(secs(0.3), quiet, &mut ca, BLOCK);
    let ob = b.feed(secs(0.4), quiet, &mut cb, BLOCK);
    let tail_a = &oa[SETTLED * 2..];
    let tail_b = &ob[(secs(0.1) + SETTLED) * 2..];
    assert!(tail_b == tail_a);
    assert!(max_abs(tail_b) > 0.01, "tail peak {}", max_abs(tail_b));
}
