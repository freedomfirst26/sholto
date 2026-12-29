//! `TimeStretch/{KeyLockStretcher,PitchMeter,KeyLockOptions}Tests.cs`. `OnByDefault` is the app's choice and stays in C#.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod parity_support;

use parity_support::noise_frames;
use sholto_dsp::Stretcher;
use sholto_dsp::grain::StereoGrainSource;
use sholto_dsp::stretch::{KeyLockParams, KeyLockStretcher};

const SR: usize = 48_000;
const CALL: usize = 960;

fn stretcher() -> KeyLockStretcher<Vec<f32>> {
    let params = KeyLockParams::default();
    let memory = vec![0.0; KeyLockStretcher::<Vec<f32>>::memory_len(&params)];
    KeyLockStretcher::new(&params, memory).unwrap()
}

fn sine_mono(frames: usize, hz: f64) -> Vec<f32> {
    (0..frames)
        .map(|i| (0.5 * (std::f64::consts::TAU * hz * i as f64 / SR as f64).sin()) as f32)
        .collect()
}

fn sine(frames: usize, hz: f64) -> Vec<f32> {
    sine_mono(frames, hz)
        .into_iter()
        .flat_map(|v| [v, v])
        .collect()
}

/// The loudest frequency in `lo..=hi`: a Hann-windowed Goertzel on a half-hertz grid, refined by a parabola.
fn dominant_hz(signal: &[f32], lo: f64, hi: f64) -> f64 {
    let n = signal.len() as f64;
    let windowed: Vec<f64> = signal
        .iter()
        .enumerate()
        .map(|(i, &v)| {
            f64::from(v) * (0.5 - 0.5 * (std::f64::consts::TAU * i as f64 / (n - 1.0)).cos())
        })
        .collect();
    let level = |hz: f64| {
        let coeff = 2.0 * (std::f64::consts::TAU * hz / SR as f64).cos();
        let (mut one, mut two) = (0.0, 0.0);
        for &v in &windowed {
            let next = v + coeff * one - two;
            two = one;
            one = next;
        }
        (one * one + two * two - coeff * one * two).ln()
    };
    let steps = ((hi - lo) * 2.0) as usize;
    let best = (0..=steps)
        .map(|s| lo + s as f64 * 0.5)
        .map(|hz| (hz, level(hz)))
        .max_by(|a, b| a.1.total_cmp(&b.1))
        .unwrap();
    let (below, above) = (level(best.0 - 0.5), level(best.0 + 0.5));
    best.0 + 0.25 * (below - above) / (below - 2.0 * best.1 + above)
}

/// `frames` frames in device-sized calls at one speed.
fn render_whole(track: &[f32], frames: usize, speed: f32) -> Vec<f32> {
    let mut source = StereoGrainSource::new(track);
    let mut stretcher = stretcher();
    let mut out = vec![0.0; frames * 2];
    let mut position = 0.0;
    for call in out.chunks_mut(CALL * 2) {
        let written = stretcher.render(&mut source, call, &mut position, speed, speed);
        assert_eq!(written, CALL);
    }
    out
}

#[test]
fn the_pitch_meter_finds_a_sine_within_a_tenth_of_a_hertz() {
    for hz in [1000.0, 1080.0] {
        let found = dominant_hz(&sine_mono(SR, hz), 800.0, 1300.0);
        assert!((found - hz).abs() < 0.1, "found {found} Hz for {hz} Hz");
    }
}

#[test]
fn the_pitch_stays_put_at_plus_and_minus_8_percent() {
    let track = sine(4 * SR, 1000.0);
    for speed in [1.08_f32, 0.92] {
        let out = render_whole(&track, 2 * SR, speed);
        let second: Vec<f32> = out[SR * 2..].iter().step_by(2).copied().collect();
        let hz = dominant_hz(&second, 800.0, 1300.0);
        assert!((hz - 1000.0).abs() <= 2.0, "measured {hz} Hz at {speed}x");
    }
}

#[test]
fn the_position_advances_exactly_by_the_speed() {
    let track = sine(2 * SR, 1000.0);
    let mut source = StereoGrainSource::new(&track);
    let mut stretcher = stretcher();
    let mut out = vec![0.0; CALL * 2];
    let mut position = 0.0;
    for _ in 0..SR / CALL {
        stretcher.render(&mut source, &mut out, &mut position, 1.08, 1.08);
    }
    assert!(
        (position - SR as f64 * f64::from(1.08_f32)).abs() <= 1e-6,
        "{position}"
    );
    assert!((position - 51_840.0).abs() <= 0.01, "{position}");
}

#[test]
fn a_ramped_speed_advances_by_the_ramp() {
    let track = sine(SR, 1000.0);
    let mut position = 0.0;
    stretcher().render(
        &mut StereoGrainSource::new(&track),
        &mut vec![0.0; CALL * 2],
        &mut position,
        1.0,
        1.1,
    );
    let mut expected = 0.0_f64;
    for i in 0..CALL {
        expected += f64::from(1.0_f32 + (1.1_f32 - 1.0) * ((i + 1) as f32 / CALL as f32));
    }
    assert!(
        (position - expected).abs() <= 1e-6,
        "{position} against {expected}"
    );
}

#[test]
fn the_render_stops_at_the_end_of_the_source() {
    let track = sine(10_000, 1000.0);
    let mut source = StereoGrainSource::new(&track);
    let mut stretcher = stretcher();
    let mut out = vec![0.0; 4096 * 2];
    let mut position = 9000.0;
    let written = stretcher.render(&mut source, &mut out, &mut position, 1.08, 1.08);
    let most = (f64::from(9999 - 9000) / 1.08).ceil() as usize;
    assert!((1..=most).contains(&written), "{written}");
    assert_eq!(
        stretcher.render(&mut source, &mut out, &mut position, 1.08, 1.08),
        0
    );
}

#[test]
fn the_first_hop_after_a_reset_is_the_source_unwindowed() {
    let track = noise_frames(SR, 1234, 0.5);
    let mut source = StereoGrainSource::new(&track);
    let mut stretcher = stretcher();
    let mut out = vec![0.0; CALL * 2];
    let mut elsewhere = 20_000.0;
    for _ in 0..5 {
        stretcher.render(&mut source, &mut out, &mut elsewhere, 1.05, 1.05);
    }
    stretcher.reset();
    let mut position = 1000.0;
    stretcher.render(&mut source, &mut out, &mut position, 1.05, 1.05);
    let hop = KeyLockParams::default().window_frames / 2;
    assert!(out[..hop * 2] == track[2000..2000 + hop * 2]);
}

#[test]
fn a_stretched_low_sine_has_no_clicks() {
    let track = sine(4 * SR, 100.0);
    for speed in [1.08_f32, 0.92] {
        let out = render_whole(&track, 2 * SR, speed);
        let step = parity_support::left(&out)
            .windows(2)
            .fold(0.0_f32, |m, w| m.max((w[1] - w[0]).abs()));
        assert!(step <= 0.05, "{speed}: largest step {step}");
    }
}

#[test]
fn the_render_allocates_nothing() {
    let track = sine(10 * SR, 1000.0);
    let mut source = StereoGrainSource::new(&track);
    let mut stretcher = stretcher();
    let mut out = vec![0.0; CALL * 2];
    let mut position = 0.0;
    stretcher.render(&mut source, &mut out, &mut position, 1.08, 1.08);
    no_alloc::run(|| {
        stretcher.render(&mut source, &mut out, &mut position, 1.08, 1.08);
    });
}
