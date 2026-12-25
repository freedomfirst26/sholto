//! The limiter, meter and mixing branches, with or without the recorded vectors.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use sholto_dsp::SetupError;
use sholto_dsp::bus::limiter::{LimiterParams, PeakLimiter};
use sholto_dsp::bus::meter::max_abs;
use sholto_dsp::bus::mix::{BusGains, HeadphoneMix, bus_gains, mix_deck_into};

const SAMPLE_RATE: u32 = 48_000;

type Limiter = PeakLimiter<Vec<f32>, Vec<i64>>;

fn limiter(params: &LimiterParams) -> Limiter {
    let floats = vec![7.0; Limiter::floats_len(SAMPLE_RATE, params)];
    let frames = vec![7; Limiter::frames_len(SAMPLE_RATE, params)];
    PeakLimiter::new(SAMPLE_RATE, params, floats, frames).unwrap()
}

/// A ramp with a tall spike now and then, on one side and then the other.
fn hot(frames: usize) -> Vec<f32> {
    let mut buf: Vec<f32> = (0..frames * 2)
        .map(|i| (i % 97) as f32 / 97.0 - 0.5)
        .collect();
    for (k, f) in (50..frames).step_by(131).enumerate() {
        buf[f * 2 + k % 2] = if k % 3 == 0 { -3.0 } else { 2.5 };
    }
    buf
}

#[test]
fn memory_that_is_too_small_is_refused() {
    let params = LimiterParams::default();
    let floats = Limiter::floats_len(SAMPLE_RATE, &params);
    let frames = Limiter::frames_len(SAMPLE_RATE, &params);
    assert_eq!((floats, frames), (72 * 2 + 73 + 72, 73));
    for (less_floats, less_frames) in [(1, 0), (0, 1)] {
        let built = PeakLimiter::new(
            SAMPLE_RATE,
            &params,
            vec![0.0; floats - less_floats],
            vec![0_i64; frames - less_frames],
        );
        assert_eq!(built.err(), Some(SetupError::MemoryTooSmall));
    }
}

#[test]
fn under_the_ceiling_the_pair_is_only_delayed() {
    let params = LimiterParams::default();
    let mut limiter = limiter(&params);
    let input: Vec<f32> = (0..600).map(|i| (i % 41) as f32 / 100.0 - 0.2).collect();
    let mut buf = input.clone();
    limiter.process(&mut buf, 2, 0);
    let latency = limiter.latency_frames() * 2;
    assert!(buf[..latency].iter().all(|&s| s == 0.0));
    assert_eq!(&buf[latency..], &input[..input.len() - latency]);
}

/// The sliding minimum and the running sum against the plain way of working them out.
#[test]
fn matches_a_brute_force_model() {
    let params = LimiterParams {
        ceiling_db: -3.0,
        lookahead_ms: 0.5,
        release_ms: 2.0,
    };
    let mut limiter = limiter(&params);
    let (lookahead, ceiling) = (limiter.latency_frames(), limiter.ceiling());
    let input = hot(2_000);
    let mut buf = input.clone();
    let blocks = [1, 30, 700, 5, 1_264];
    let mut at = 0;
    for frames in blocks {
        limiter.process(&mut buf[at..at + frames * 2], 2, 0);
        at += frames * 2;
    }

    let alpha = (1.0 - (-1000.0 / (2.0 * 48_000.0_f64)).exp()) as f32;
    let mut needs = Vec::new();
    let mut boxed = vec![1.0_f32; lookahead];
    let (mut released, mut sum, mut f) = (1.0_f32, lookahead as f64, 0);
    for frames in blocks {
        for _ in 0..frames {
            let peak = input[f * 2].abs().max(input[f * 2 + 1].abs());
            needs.push(if peak > ceiling { ceiling / peak } else { 1.0 });
            let held = needs[f.saturating_sub(lookahead)..]
                .iter()
                .fold(f32::INFINITY, |a, &b| a.min(b));
            released = (released + (1.0 - released) * alpha).min(held);
            sum += f64::from(released - boxed[f % lookahead]);
            boxed[f % lookahead] = released;
            let gain = ((sum / lookahead as f64) as f32).min(1.0);
            for side in 0..2 {
                let delayed = if f >= lookahead {
                    input[(f - lookahead) * 2 + side]
                } else {
                    0.0
                };
                let scaled = if gain < 1.0 { delayed * gain } else { delayed };
                let wanted = scaled.clamp(-ceiling, ceiling);
                assert_eq!(buf[f * 2 + side], wanted, "frame {f} side {side}");
            }
            f += 1;
        }
        sum = boxed.iter().map(|&g| f64::from(g)).fold(0.0, |a, b| a + b);
    }
}

#[test]
fn without_lookahead_a_peak_is_caught_at_once() {
    let params = LimiterParams {
        lookahead_ms: 0.0,
        ..LimiterParams::default()
    };
    let mut limiter = limiter(&params);
    assert_eq!(limiter.latency_frames(), 0);
    let mut buf = [2.0_f32, -1.0];
    limiter.process(&mut buf, 2, 0);
    let ceiling = limiter.ceiling();
    assert!((buf[0] - ceiling).abs() < 1e-6 && buf[0] <= ceiling);
    assert!((buf[1] + ceiling / 2.0).abs() < 1e-6);
}

#[test]
fn only_the_chosen_pair_is_touched_and_a_short_frame_is_left_alone() {
    let mut limiter = limiter(&LimiterParams::default());
    let mut buf = [5.0_f32; 4 * 8 + 3];
    limiter.process(&mut buf, 4, 2);
    for frame in buf.chunks_exact(4) {
        assert_eq!(frame[..2], [5.0, 5.0]);
        assert_eq!(frame[2..], [0.0, 0.0]);
    }
    assert_eq!(buf[32..], [5.0; 3]);
    limiter.process(&mut buf, 0, 0);
}

#[test]
fn a_not_a_number_does_not_pull_the_gain_down() {
    let params = LimiterParams {
        lookahead_ms: 0.0,
        ..LimiterParams::default()
    };
    let mut limiter = limiter(&params);
    let mut buf = [f32::NAN, 0.5, 0.25, -0.25];
    limiter.process(&mut buf, 2, 0);
    assert!(buf[0].is_nan());
    assert_eq!(buf[1..], [0.5, 0.25, -0.25]);
}

#[test]
fn the_meter_reads_the_largest_absolute_sample() {
    assert_eq!(max_abs(&[]), 0.0);
    assert_eq!(max_abs(&[0.25, -0.75, 0.5]), 0.75);
    // In the vector part and in the tail of the C# loop.
    for at in [0, 9] {
        let mut samples = [0.5_f32; 11];
        samples[at] = f32::NAN;
        assert!(max_abs(&samples).is_nan());
    }
}

#[test]
fn bus_gains_follow_the_knob_and_master_cue() {
    let gains = |cue, master_cue, knob| bus_gains(cue, 0.5, master_cue, knob);
    let both = |cue| BusGains { master: 0.5, cue };
    assert_eq!(gains(true, false, None), both(1.0));
    assert_eq!(gains(false, false, None), both(0.0));
    assert_eq!(gains(true, true, None), both(1.5));
    assert_eq!(gains(false, true, None), both(0.5));
    // Once turned, the knob alone sets the master side.
    let cue_only = Some(HeadphoneMix::new(1.0, 0.0));
    assert_eq!(gains(true, true, cue_only), both(1.0));
    let master_only = Some(HeadphoneMix::new(0.0, 1.0));
    assert_eq!(gains(true, false, master_only), both(0.5));
}

#[test]
fn each_layout_gets_its_own_channels() {
    let stereo = [1.0_f32, 2.0, 3.0, 4.0];
    let gains = BusGains {
        master: 0.5,
        cue: 2.0,
    };
    let mixed = |channels: usize| {
        let mut buf = vec![1.0_f32; 2 * channels];
        mix_deck_into(&mut buf, &stereo, 2, channels, gains);
        buf
    };
    assert_eq!(mixed(2), [1.5, 2.0, 2.5, 3.0]);
    assert_eq!(mixed(3), [1.5, 2.0, 1.0, 2.5, 3.0, 1.0]);
    assert_eq!(mixed(4), [1.5, 2.0, 3.0, 5.0, 2.5, 3.0, 7.0, 9.0]);
    assert_eq!(
        mixed(6),
        [1.5, 2.0, 3.0, 5.0, 1.0, 1.0, 2.5, 3.0, 7.0, 9.0, 1.0, 1.0]
    );
}

#[test]
fn a_callback_of_bus_work_does_not_allocate() {
    let mut master = limiter(&LimiterParams::default());
    let mut cue = limiter(&LimiterParams::default());
    let stereo = hot(960);
    let mut two = vec![0.0_f32; 960 * 2];
    let mut four = vec![0.0_f32; 960 * 4];
    no_alloc::run(|| {
        let gains = bus_gains(true, 1.0, true, None);
        let _ = max_abs(&stereo);
        mix_deck_into(&mut two, &stereo, 960, 2, gains);
        mix_deck_into(&mut four, &stereo, 960, 4, gains);
        master.process(&mut two, 2, 0);
        master.process(&mut four, 4, 0);
        cue.process(&mut four, 4, 2);
    });
}
