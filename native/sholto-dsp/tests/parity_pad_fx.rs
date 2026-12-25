//! `Effects/{CrushEffect,ReverbEffect,FlangerEffect,TransEffect,FilterSweepEffect,PadEffectOptions}Tests.cs`.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod parity_support;

use std::collections::BTreeSet;

use parity_support::{
    Fx, RATE, SR, Unit, assert_places, frames, left, max_diff, noise, rms, silence, sine, tone,
};
use sholto_dsp::fx::crush::DEFAULT_AMOUNT;
use sholto_dsp::fx::flanger::FlangerParams;
use sholto_dsp::fx::reverb::ReverbParams;
use sholto_dsp::fx::sweep::SweepParams;
use sholto_dsp::fx::trans::{ID as TRANS, TransClock};

const ENABLED: u32 = 0;
const BEATS: u32 = 1;
const AMOUNT: u32 = 1;
const BLOCK: usize = parity_support::BLOCK;

/// The crush tests build the effect by hand, with a drive reference of 1.
fn crush() -> Fx {
    Fx::with_drive("crush", 1.0)
}

fn crush_run(fx: &mut Fx, count: usize, cursor: &mut usize) -> Vec<f32> {
    fx.feed(count, tone, cursor, 64)
}

#[test]
fn a_disengaged_crush_leaves_the_signal_untouched() {
    let mut cursor = 0;
    let out = crush_run(&mut crush(), 4800, &mut cursor);
    for i in 0..4800 {
        assert_eq!(out[i * 2], tone(i), "frame {i}");
    }
}

#[test]
fn crush_at_full_amount_has_few_levels_and_holds_samples() {
    let mut fx = crush();
    fx.set(AMOUNT, 1.0);
    fx.set(ENABLED, 1.0);
    let mut cursor = 0;
    crush_run(&mut fx, SR / 2, &mut cursor);
    let out = left(&crush_run(&mut fx, 4800, &mut cursor));
    let levels: BTreeSet<i64> = out
        .iter()
        .map(|&v| (v * 10_000.0).round_ties_even() as i64)
        .collect();
    let repeats = out.windows(2).filter(|w| w[0] == w[1]).count();
    assert!(levels.len() <= 9, "{} levels: {levels:?}", levels.len());
    assert!(repeats as f64 > 4800.0 * 0.8, "{repeats} repeated samples");
}

#[test]
fn engaged_crush_is_clearly_audible_and_never_louder_than_the_input() {
    for amount in [f64::from(DEFAULT_AMOUNT), 0.0] {
        let mut fx = crush();
        fx.set(AMOUNT, amount);
        fx.set(ENABLED, 1.0);
        let mut cursor = 0;
        crush_run(&mut fx, SR / 2, &mut cursor);
        let start = cursor;
        let out = left(&crush_run(&mut fx, SR, &mut cursor));
        let (mut err, mut dry, mut out_peak, mut in_peak) = (0.0_f64, 0.0_f64, 0.0_f64, 0.0_f64);
        for (i, &o) in out.iter().enumerate() {
            let x = tone(start + i);
            err += f64::from((o - x) * (o - x));
            dry += f64::from(x * x);
            out_peak = out_peak.max(f64::from(o.abs()));
            in_peak = in_peak.max(f64::from(x.abs()));
        }
        let err_db = 10.0 * (err / dry).log10();
        assert!(
            err_db > -20.0,
            "{amount}: error only {err_db} dB relative to dry"
        );
        assert!(
            out_peak <= in_peak + 1e-6,
            "{amount}: peak {out_peak} above {in_peak}"
        );
    }
}

#[test]
fn crush_engage_and_release_do_not_click() {
    let max_jump = |x: &[f32]| {
        left(x)
            .windows(2)
            .fold(0.0_f32, |m, w| m.max((w[1] - w[0]).abs()))
    };
    let mut fx = crush();
    fx.set(AMOUNT, 1.0);
    let mut cursor = 0;
    crush_run(&mut fx, 2432, &mut cursor);
    fx.set(ENABLED, 1.0);
    let on = crush_run(&mut fx, 2432, &mut cursor);
    let steady = crush_run(&mut fx, 2432, &mut cursor);
    fx.set(ENABLED, 0.0);
    let off = crush_run(&mut fx, 2432, &mut cursor);
    let ceiling = max_jump(&steady) * 1.05 + 0.05;
    assert!(
        max_jump(&on) <= ceiling,
        "click on engage: {} over {ceiling}",
        max_jump(&on)
    );
    assert!(max_jump(&off) <= ceiling, "click on release");
    let clean = crush_run(&mut fx, 1280, &mut cursor);
    for i in 960..1280 {
        assert_places(
            f64::from(tone(cursor - 1280 + i)),
            f64::from(clean[i * 2]),
            3,
        );
    }
}

#[test]
fn crush_processing_does_not_allocate() {
    let mut fx = crush();
    fx.set(ENABLED, 1.0);
    let mut buf = vec![0.0_f32; 2048];
    fx.process(&mut buf);
    no_alloc::run(|| fx.process(&mut buf));
}

fn decay_seconds(fx: &Fx) -> f64 {
    let Unit::Reverb(control, _) = &fx.unit else {
        panic!("not a reverb");
    };
    control.decay_seconds()
}

#[test]
fn a_reverb_impulse_decays_60_db_in_the_beat_synced_rt60() {
    let mut reverb = Fx::new("reverb");
    reverb.set_tempo(120.0);
    reverb.set(BEATS, 4.0);
    reverb.set(ENABLED, 1.0);
    let rt60 = 4.0 * 60.0 / 120.0;
    assert_places(rt60, decay_seconds(&reverb), 9);
    let mut input = silence(0.1 + 3.0);
    let impulse = frames(0.1);
    input[2 * impulse] = 1.0;
    input[2 * impulse + 1] = 1.0;
    let out = left(&reverb.run(&input, BLOCK));
    let window = frames(0.05);
    let (mut peak, mut peak_at) = (0.0, 0);
    let mut t = impulse + 1;
    while t + window < out.len() {
        let r = rms(&out, t, window);
        if r > peak {
            peak = r;
            peak_at = t;
        }
        t += window / 5;
    }
    let mut fell = None;
    let mut t = peak_at;
    while t + window < out.len() {
        if 20.0 * (rms(&out, t, window) / peak).log10() <= -60.0 {
            fell = Some(t);
            break;
        }
        t += window / 5;
    }
    let seconds = (fell.expect("the tail never fell 60 dB") - impulse) as f64 / f64::from(RATE);
    assert!(
        (rt60 * 0.75..=rt60 * 1.25).contains(&seconds),
        "60 dB after {seconds} s"
    );
}

#[test]
fn reverb_off_lets_the_tail_ring_and_new_input_passes_dry() {
    let primed = || {
        let mut r = Fx::new("reverb");
        r.set(ENABLED, 1.0);
        r.run(&noise(0.2, 11), BLOCK);
        r.set(ENABLED, 0.0);
        r.run(&silence(0.1), BLOCK);
        r
    };
    let (mut a, mut b) = (primed(), primed());
    let new_input = sine(1.5, 440.0);
    let with_tone = a.run(&new_input, BLOCK);
    let with_silence = b.run(&silence(1.5), BLOCK);
    let tail_over_tone: Vec<f32> = with_tone
        .iter()
        .zip(&new_input)
        .map(|(w, t)| w - t)
        .collect();
    let leak = max_diff(&tail_over_tone, &with_silence);
    assert!(
        leak < 1e-5,
        "new input should not enter the reverb ({leak})"
    );
    let tail = left(&with_silence);
    let early = rms(&tail, 0, frames(0.1));
    let late = rms(&tail, frames(1.3), frames(0.1));
    assert!(early > 1e-4, "tail should ring after off (rms {early})");
    assert!(late < early * 0.5, "tail should decay ({early} -> {late})");
}

#[test]
fn reverb_beats_are_clamped_and_the_decay_time_to_the_options() {
    let mut reverb = Fx::new("reverb");
    reverb.set_tempo(120.0);
    reverb.set(BEATS, 100.0);
    // 16 beats at 120 BPM are 8 s; the unclamped 100 would be held to 12.
    assert_places(8.0, decay_seconds(&reverb), 9);
    reverb.set_tempo(60.0);
    assert_places(12.0, decay_seconds(&reverb), 9);
    reverb.set(BEATS, 1.0);
    reverb.set_tempo(400.0);
    assert_places(0.3, decay_seconds(&reverb), 9);
}

/// RBJ band-pass with a constant 0 dB peak, over a mono signal.
fn band_pass(x: &[f32], hz: f64, q: f64) -> Vec<f32> {
    let w = std::f64::consts::TAU * hz / f64::from(RATE);
    let alpha = w.sin() / (2.0 * q);
    let a0 = 1.0 + alpha;
    let (b0, b2, a1, a2) = (
        alpha / a0,
        -alpha / a0,
        -2.0 * w.cos() / a0,
        (1.0 - alpha) / a0,
    );
    let (mut x1, mut x2, mut y1, mut y2) = (0.0, 0.0, 0.0, 0.0);
    x.iter()
        .map(|&s| {
            let v = b0 * f64::from(s) + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1;
            x1 = f64::from(s);
            y2 = y1;
            y1 = v;
            v as f32
        })
        .collect()
}

#[test]
fn the_flanger_notch_sweep_repeats_every_beats_at_the_tempo() {
    let mut flanger = Fx::new("flanger");
    flanger.set_tempo(120.0);
    flanger.set(BEATS, 1.0);
    flanger.set(ENABLED, 1.0);
    let period = 60.0 / 120.0;
    let Unit::Flanger(control, _) = &flanger.unit else {
        panic!("not a flanger");
    };
    assert_places(
        period,
        1.0 / (control.settings().phase_step * f64::from(RATE)),
        9,
    );
    let band = band_pass(&left(&flanger.run(&noise(4.5, 5), BLOCK)), 1000.0, 4.0);
    let (window, hop) = (frames(0.01), frames(0.002));
    let mut envelope = Vec::new();
    let mut t = frames(0.5);
    while t + window < band.len() {
        envelope.push(rms(&band, t, window));
        t += hop;
    }
    let mean = envelope.iter().sum::<f64>() / envelope.len() as f64;
    let e: Vec<f64> = envelope.iter().map(|v| v - mean).collect();
    let period_hops = (period * f64::from(RATE) / hop as f64).round_ties_even() as usize;
    let (mut best, mut best_corr) = (0, f64::MIN);
    for lag in (period_hops as f64 * 0.6) as usize..=(period_hops as f64 * 1.4) as usize {
        let c: f64 =
            e.iter().zip(&e[lag..]).map(|(a, b)| a * b).sum::<f64>() / (e.len() - lag) as f64;
        if c > best_corr {
            best_corr = c;
            best = lag;
        }
    }
    let measured = (best * hop) as f64 / f64::from(RATE);
    assert!(
        (period * 0.95..=period * 1.05).contains(&measured),
        "notch period {measured} s"
    );
}

#[test]
fn a_flanger_read_a_hair_below_zero_wraps_to_the_start_of_the_line() {
    let mut flanger = Fx::new("flanger");
    flanger.set_tempo(130.0);
    flanger.set(BEATS, 16.0);
    flanger.set(ENABLED, 1.0);
    let wet = flanger.run(&noise(25.0, 7), 512);
    assert!(wet.iter().all(|v| v.is_finite()));
}

fn attach(trans: &mut Fx, position_frames: usize) {
    let Unit::Trans(_, sound) = &mut trans.unit else {
        panic!("not a trans");
    };
    sound.set_clock(Some(TransClock {
        position_frames: position_frames as i64,
        speed: 1.0,
    }));
}

fn set_grid(trans: &mut Fx, anchor: f64, period: f64) {
    let Unit::Trans(control, sound) = &mut trans.unit else {
        panic!("not a trans");
    };
    sound.set(control.set_grid(Some(anchor), period));
}

#[test]
fn trans_has_the_id_and_params_the_pad_and_arrows_use() {
    assert_eq!(TRANS, "trans");
    let beats = Fx::params(TRANS).iter().find(|p| p.id == BEATS).unwrap();
    assert_eq!((beats.min, beats.max, beats.default), (0.0625, 1.0, 0.25));
}

#[test]
fn a_trans_that_is_off_passes_the_signal_through_untouched() {
    let mut buffer = vec![1.0_f32; 4800 * 2];
    Fx::new(TRANS).process(&mut buffer);
    assert!(buffer.iter().all(|&s| s == 1.0));
}

#[test]
fn a_grid_locked_trans_is_open_for_the_first_half_of_each_cycle_whatever_the_buffers() {
    let mut trans = Fx::new(TRANS);
    set_grid(&mut trans, 0.1, 0.5);
    trans.set(BEATS, 1.0);
    trans.set(ENABLED, 1.0);
    let mut output = vec![0.0_f32; SR * 2];
    let mut frame = 0;
    while frame < output.len() {
        let n = 437.min(output.len() - frame);
        let mut buffer = vec![1.0_f32; n * 2];
        attach(&mut trans, frame + n);
        trans.process(&mut buffer);
        for (o, b) in output[frame..frame + n].iter_mut().zip(left(&buffer)) {
            *o = b;
        }
        frame += n;
    }
    let at = |sec: f64| output[(sec * SR as f64) as usize];
    for (sec, expected) in [
        (0.1 + 0.05, 1.0),
        (0.1 + 0.2, 1.0),
        (0.1 + 0.3, 0.0),
        (0.1 + 0.45, 0.0),
        (0.1 + 0.5 + 0.1, 1.0),
        (0.1 + 1.0 + 0.4, 0.0),
    ] {
        assert_eq!(at(sec), expected, "at {sec} s");
    }
}

#[test]
fn trans_gate_edges_ramp_so_nothing_jumps_and_it_closes_fully() {
    let mut trans = Fx::new(TRANS);
    trans.set(BEATS, 0.0625);
    trans.set(ENABLED, 1.0);
    let mut buffer = vec![1.0_f32; SR * 2];
    trans.process(&mut buffer);
    let out = left(&buffer);
    let max_step = out
        .windows(2)
        .fold(0.0_f32, |m, w| m.max((w[1] - w[0]).abs()));
    assert!(max_step < 0.02, "largest sample-to-sample step {max_step}");
    assert_eq!(out.iter().fold(1.0_f32, |m, &v| m.min(v)), 0.0);
}

#[test]
fn releasing_the_trans_ramps_open_to_a_clean_pass_through() {
    let mut trans = Fx::new(TRANS);
    set_grid(&mut trans, 0.0, 0.5);
    trans.set(BEATS, 1.0);
    trans.set(ENABLED, 1.0);
    let mut end = SR * 3 / 10;
    attach(&mut trans, end);
    trans.process(&mut vec![1.0_f32; SR * 3 / 10 * 2]);
    trans.set(ENABLED, 0.0);
    let mut after = vec![1.0_f32; 2400 * 2];
    end += 2400;
    attach(&mut trans, end);
    trans.process(&mut after);
    assert_eq!(after[after.len() - 2..], [1.0, 1.0]);
}

#[test]
fn a_5_khz_tone_is_cut_hardest_half_way_through_the_filter_sweep() {
    let mut filter = Fx::new("filtersweep");
    filter.set_tempo(120.0);
    filter.set(BEATS, 1.0);
    filter.set(ENABLED, 1.0);
    let period = 60.0 / 120.0;
    let Unit::Sweep(control, _) = &filter.unit else {
        panic!("not a sweep");
    };
    assert_places(
        period,
        1.0 / (control.settings().phase_step * f64::from(RATE)),
        9,
    );
    let out = left(&filter.run(&sine(1.5, 5000.0), BLOCK));
    let window = frames(0.02);
    let start = frames(period);
    let levels: Vec<(f64, f64)> = (0..=frames(period))
        .step_by(frames(0.001))
        .map(|c| {
            let db = 20.0 * rms(&out, start + c - window / 2, window).log10();
            (c as f64 / f64::from(RATE), db)
        })
        .collect();
    let lowest = levels.iter().min_by(|a, b| a.1.total_cmp(&b.1)).unwrap();
    let highest = levels.iter().max_by(|a, b| a.1.total_cmp(&b.1)).unwrap();
    assert!(
        (period * 0.45..=period * 0.55).contains(&lowest.0),
        "lowest at {}",
        lowest.0
    );
    assert!(
        highest.1 - lowest.1 >= 20.0,
        "sweep depth {} dB",
        highest.1 - lowest.1
    );
    assert!(levels[0].1 >= highest.1 - 3.0, "start {} dB", levels[0].1);
    assert!(levels[levels.len() - 1].1 >= highest.1 - 3.0, "end");
}

#[test]
fn the_pad_effect_defaults_are_pinned() {
    let reverb = ReverbParams::default();
    assert_eq!(
        (
            reverb.min_seconds,
            reverb.max_seconds,
            reverb.damping,
            reverb.wet_gain,
            reverb.input_gain
        ),
        (0.3, 12.0, 0.4, 0.35, 0.1)
    );
    let flanger = FlangerParams::default();
    assert_eq!(
        (flanger.min_delay_ms, flanger.max_delay_ms, flanger.feedback),
        (0.3, 4.0, 0.5)
    );
    let sweep = SweepParams::default();
    assert_eq!(
        (sweep.resonance, sweep.min_hz, sweep.max_hz),
        (1.5, 150.0, 10000.0)
    );
}
