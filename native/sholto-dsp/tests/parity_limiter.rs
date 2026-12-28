//! `GainStaging/PeakLimiterTests.cs` and `GainStagingOptionsTests.cs` (headroom and drive reference are the engine's and
//! the effects' own defaults).

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use sholto_dsp::bus::limiter::{LimiterParams, PeakLimiter};

const RATE: u32 = 48_000;

type Limiter = PeakLimiter<Vec<f32>, Vec<i64>>;

fn limiter() -> Limiter {
    let params = LimiterParams::default();
    let floats = vec![0.0; Limiter::floats_len(RATE, &params)];
    let frames = vec![0; Limiter::frames_len(RATE, &params)];
    Limiter::new(RATE, &params, floats, frames).unwrap()
}

fn tone(frames: usize, channels: usize, amplitude: impl Fn(usize) -> f32) -> Vec<f32> {
    (0..frames)
        .flat_map(|f| {
            let s =
                amplitude(f) * (2.0 * std::f32::consts::PI * 997.0 * f as f32 / RATE as f32).sin();
            std::iter::repeat_n(s, channels)
        })
        .collect()
}

#[test]
fn under_the_ceiling_the_bus_is_only_delayed_bit_for_bit() {
    let mut limiter = limiter();
    let input = tone(4800, 2, |_| 0.8);
    let mut out = input.clone();
    limiter.process(&mut out, 2, 0);
    let delay = limiter.latency_frames();
    assert_eq!(delay, 72);
    assert!(out[..delay * 2].iter().all(|&s| s == 0.0));
    assert!(out[delay * 2..] == input[..input.len() - delay * 2]);
}

#[test]
fn a_sudden_peak_never_crosses_the_ceiling() {
    let mut limiter = limiter();
    // Quiet, a jump to +18 dBFS, quiet again: the worst case for an attack.
    let mut buf = tone(48_000, 2, |f| {
        if (10_000..20_000).contains(&f) {
            8.0
        } else {
            0.3
        }
    });
    for chunk in buf.chunks_mut(960 * 2) {
        limiter.process(chunk, 2, 0);
    }
    let ceiling = limiter.ceiling();
    assert!(buf.iter().all(|s| s.abs() <= ceiling));
}

#[test]
fn only_its_own_two_channels_of_a_four_channel_buffer_are_touched() {
    let mut limiter = limiter();
    let mut buf = tone(4800, 4, |_| 4.0);
    let before = buf.clone();
    limiter.process(&mut buf, 4, 2);
    for (f, (now, was)) in buf.chunks_exact(4).zip(before.chunks_exact(4)).enumerate() {
        assert_eq!(now[..2], was[..2], "frame {f}");
        assert!(now[2].abs() <= limiter.ceiling(), "frame {f}");
    }
}

#[test]
fn after_the_peak_the_gain_recovers_to_unity() {
    let mut limiter = limiter();
    limiter.process(&mut tone(4800, 2, |_| 4.0), 2, 0);
    let mut quiet = tone(48_000, 2, |_| 0.5);
    limiter.process(&mut quiet, 2, 0);
    let peak = quiet[quiet.len() - 4800 * 2..]
        .iter()
        .fold(0.0_f32, |m, s| m.max(s.abs()));
    assert!(
        ((peak * 1000.0).round_ties_even() - 500.0).abs() < 0.5,
        "{peak}"
    );
}

#[test]
fn processing_allocates_nothing() {
    let mut limiter = limiter();
    let mut buf = tone(960, 4, |f| if f % 300 < 150 { 6.0 } else { 0.2 });
    limiter.process(&mut buf, 4, 0);
    no_alloc::run(|| limiter.process(&mut buf, 4, 0));
}

#[test]
fn the_limiter_defaults_are_the_designed_staging() {
    let params = LimiterParams::default();
    assert_eq!(
        (params.ceiling_db, params.lookahead_ms, params.release_ms),
        (-1.0, 1.5, 80.0)
    );
}
