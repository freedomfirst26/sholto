//! `DspHygieneTests.cs`. Rust state cannot be walked by reflection: the delay lines, filter states and held samples are
//! lent by the caller and are inspected here; the few smoothers kept inside the structs are covered by `smooth_toward`.

mod parity_support;

use parity_support::{DEFAULT_REFERENCE, Fx, RATE, SR};
use sholto_dsp::Effect;
use sholto_dsp::fx::color_filter::{ColorFilter, ColorFilterControl};
use sholto_dsp::fx::echo::{Echo, EchoControl};
use sholto_dsp::fx::eq::{Eq, EqControl};
use sholto_dsp::fx::roll::{Roll, RollControl};
use sholto_dsp::fx::smooth::smooth_toward;
use sholto_dsp::fx::stage::OutputStage;

const BLOCK: usize = 480;

fn tone(frame: usize) -> f32 {
    let part = |hz: f32| (2.0 * std::f32::consts::PI * hz * frame as f32 / RATE as f32).sin();
    0.5 * part(440.0) + 0.3 * part(60.0) + 0.1 * part(7000.0)
}

/// `seconds` of `source` through the effect in 10 ms stereo blocks.
fn run(
    mut process: impl FnMut(&mut [f32]),
    seconds: f64,
    source: impl Fn(usize) -> f32,
    cursor: &mut usize,
) {
    let count = (seconds * SR as f64) as usize;
    let mut buf = vec![0.0_f32; BLOCK * 2];
    for done in (0..count).step_by(BLOCK) {
        for (i, frame) in buf.chunks_exact_mut(2).enumerate() {
            frame.fill(source(*cursor + done + i));
        }
        process(&mut buf);
    }
    *cursor += count;
}

#[test]
fn a_float_one_pole_heading_for_unity_sticks_short_of_it_without_the_snap() {
    let alpha = 0.00045_f32;
    let mut g = 0.5_f32;
    for _ in 0..10 * SR {
        g += (1.0 - g) * alpha;
    }
    assert_ne!(g, 1.0);
    assert!(1.0 - g > 1e-5, "stuck at {g}");
    let mut s = 0.5_f32;
    let mut steps = 0;
    while s != 1.0 && steps < 10 * SR {
        s = smooth_toward(s, 1.0, alpha);
        steps += 1;
    }
    assert_eq!(s, 1.0);
}

#[test]
fn a_smoother_heading_for_zero_lands_on_zero_not_a_subnormal() {
    let alpha = 0.004_158_010_1_f32; // the 5 ms ramp at 48 kHz
    let (mut plain, mut snapped) = (1.0_f32, 1.0_f32);
    for _ in 0..60 * SR {
        plain += (0.0 - plain) * alpha;
        snapped = smooth_toward(snapped, 0.0, alpha);
    }
    assert!(plain.is_subnormal(), "plain one-pole ended on {plain:e}");
    assert_eq!(snapped, 0.0);
}

fn untouched(eq: &mut Fx, cursor: &mut usize) -> bool {
    let input: Vec<f32> = (0..BLOCK).flat_map(|i| [tone(*cursor + i); 2]).collect();
    let mut buf = input.clone();
    eq.process(&mut buf);
    *cursor += BLOCK;
    buf == input
}

#[test]
fn the_eq_s_unity_fast_path_is_re_entered_after_half_to_unity() {
    let mut eq = Fx::new("eq3");
    let mut cursor = 0;
    run(|b| eq.process(b), 0.5, tone, &mut cursor);
    assert!(
        untouched(&mut eq, &mut cursor),
        "a fresh EQ passes the input through"
    );
    for band in 0..3 {
        eq.set(band, 0.5);
    }
    run(|b| eq.process(b), 1.0, tone, &mut cursor);
    assert!(!untouched(&mut eq, &mut cursor), "at 0.5 the EQ filters");
    for band in 0..3 {
        eq.set(band, 1.0);
    }
    run(|b| eq.process(b), 1.0, tone, &mut cursor);
    assert!(
        untouched(&mut eq, &mut cursor),
        "back at unity the bypass is bit exact"
    );
}

#[test]
fn the_eq_crossfades_into_the_bypass_without_a_step() {
    let mut eq = Fx::new("eq3");
    let mut cursor = 0;
    eq.set(0, 0.5);
    run(|b| eq.process(b), 1.0, tone, &mut cursor);
    eq.set(0, 1.0);
    let (mut max_tone, mut max_out) = (0.0_f32, 0.0_f32);
    let mut prev_in = tone(cursor - 1);
    let mut prev_out: Option<f32> = None;
    for _ in 0..2 * SR / BLOCK {
        let mut buf: Vec<f32> = (0..BLOCK).flat_map(|i| [tone(cursor + i); 2]).collect();
        eq.process(&mut buf);
        for i in 0..BLOCK {
            let x = tone(cursor + i);
            max_tone = max_tone.max((x - prev_in).abs());
            if let Some(p) = prev_out {
                max_out = max_out.max((buf[i * 2] - p).abs());
            }
            prev_in = x;
            prev_out = Some(buf[i * 2]);
        }
        cursor += BLOCK;
    }
    assert!(
        max_out < max_tone * 1.5,
        "largest step {max_out} vs the tone's own {max_tone}"
    );
}

fn assert_no_subnormals(name: &str, memory: &[f32]) {
    let count = memory.iter().filter(|v| v.is_subnormal()).count();
    assert_eq!(count, 0, "{name}: subnormal state");
}

/// Two seconds of tone, the release, then a minute of silence; then the lent memory is looked through.
fn minute_of_silence(
    sound: &mut dyn Effect,
    stage: &mut OutputStage<&mut [f32]>,
    release: impl FnOnce(&mut dyn Effect),
) {
    let mut cursor = 0;
    run(|b| stage.process(b, 2, sound), 2.0, tone, &mut cursor);
    release(sound);
    run(|b| stage.process(b, 2, sound), 60.0, |_| 0.0, &mut cursor);
}

#[test]
fn no_lent_state_stays_subnormal_after_a_minute_of_silence() {
    let dry_len = OutputStage::<Vec<f32>>::scratch_len(2);

    {
        let mut control = EqControl::default();
        for (band, gain) in [(0, 0.5), (1, 1.5), (2, 0.2)] {
            control.apply(band, gain);
        }
        let mut state = vec![0.0; Eq::<Vec<f32>>::state_len(2)];
        let mut dry = vec![0.0; dry_len];
        let mut stage = OutputStage::new(RATE, 2, &mut dry[..]).unwrap();
        let mut sound = Eq::new(RATE, 2, EqControl::default().settings(), &mut state[..]).unwrap();
        sound.set(control.settings());
        minute_of_silence(&mut sound, &mut stage, |_| {});
        assert_no_subnormals("eq", &state);
        assert_no_subnormals("eq dry", &dry);
    }

    for (name, position) in [("filter-lp", 0.2_f32), ("filter-hp", 0.8)] {
        let mut control = ColorFilterControl::new(RATE);
        control.apply(0, f64::from(position));
        let mut state = vec![0.0; ColorFilter::<Vec<f32>>::state_len(2)];
        let mut dry = vec![0.0; dry_len];
        let mut stage = OutputStage::new(RATE, 2, &mut dry[..]).unwrap();
        let mut sound =
            ColorFilter::new(2, DEFAULT_REFERENCE, control.settings(), &mut state[..]).unwrap();
        minute_of_silence(&mut sound, &mut stage, |_| {});
        assert_no_subnormals(name, &state);
        assert_no_subnormals(name, &dry);
    }

    {
        let mut control = EchoControl::new(RATE);
        control.apply(0, 1.0);
        let mut memory = vec![0.0; Echo::<Vec<f32>>::memory_len(RATE, 2)];
        let mut dry = vec![0.0; dry_len];
        let mut stage = OutputStage::new(RATE, 2, &mut dry[..]).unwrap();
        let mut sound = Echo::new(RATE, 2, control.settings(), &mut memory[..]).unwrap();
        let mut cursor = 0;
        run(|b| stage.process(b, 2, &mut sound), 2.0, tone, &mut cursor);
        if let Some(off) = control.apply(0, 0.0) {
            sound.set(off);
        }
        run(
            |b| stage.process(b, 2, &mut sound),
            60.0,
            |_| 0.0,
            &mut cursor,
        );
        assert_no_subnormals("echo", &memory);
        assert_no_subnormals("echo dry", &dry);
    }

    {
        let mut control = RollControl::new(RATE);
        control.apply(0, 1.0);
        let mut memory = vec![0.0; Roll::<Vec<f32>>::memory_len(RATE, 2)];
        let mut dry = vec![0.0; dry_len];
        let mut stage = OutputStage::new(RATE, 2, &mut dry[..]).unwrap();
        let mut sound = Roll::new(RATE, 2, control.settings(), &mut memory[..]).unwrap();
        let mut cursor = 0;
        run(|b| stage.process(b, 2, &mut sound), 2.0, tone, &mut cursor);
        if let Some(off) = control.apply(0, 0.0) {
            sound.set(off);
        }
        run(
            |b| stage.process(b, 2, &mut sound),
            60.0,
            |_| 0.0,
            &mut cursor,
        );
        assert_no_subnormals("roll", &memory);
        assert_no_subnormals("roll dry", &dry);
    }
}
