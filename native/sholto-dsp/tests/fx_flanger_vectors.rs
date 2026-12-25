#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod r6_common;

use r6_common::{RATE, Rig, pad};
use sholto_dsp::fx::flanger::*;
use sholto_dsp::{Effect, SetupError};

struct FlangerRig(FlangerControl, Flanger<Vec<f32>>);

impl Rig for FlangerRig {
    fn param(&mut self, id: u32, value: f64) {
        if let Some(settings) = self.0.apply(id, value) {
            self.1.set(settings);
        }
    }
    fn tempo(&mut self, bpm: f64) {
        let settings = self.0.set_tempo(bpm);
        self.1.set(settings);
    }
    fn switch_off(&mut self) {
        let settings = self.0.reset();
        self.1.set(settings);
    }
    fn sound(&mut self) -> &mut dyn Effect {
        &mut self.1
    }
}

fn build(channels: usize, params: FlangerParams) -> FlangerRig {
    let control = FlangerControl::new(RATE);
    let memory = vec![9.0; Flanger::<Vec<f32>>::memory_len(RATE, channels, &params)];
    let sound = Flanger::new(RATE, channels, params, control.settings(), memory).expect("flanger");
    FlangerRig(control, sound)
}

fn noise(len: usize) -> Vec<f32> {
    (0..len)
        .map(|i| ((i * 37 % 101) as f32 - 50.0) / 101.0 + 0.001)
        .collect()
}

#[test]
fn vectors() {
    r6_common::run("fx-flanger", 0.0, |setup, channels| {
        let params = FlangerParams {
            min_delay_ms: pad(setup, "flangerMinDelayMs"),
            max_delay_ms: pad(setup, "flangerMaxDelayMs"),
            feedback: pad(setup, "flangerFeedback"),
        };
        Box::new(build(channels, params))
    });
}

#[test]
fn table_and_defaults_are_the_csharp_ones() {
    r6_common::check_catalog(ID, PARAMS);
    let d = FlangerParams::default();
    assert_eq!(
        (d.min_delay_ms, d.max_delay_ms, d.feedback),
        (0.3, 4.0, 0.5)
    );
}

#[test]
fn the_period_follows_the_length_and_the_tempo() {
    let mut control = FlangerControl::new(RATE);
    assert_eq!(control.settings().phase_step, 1.0 / 360_000.0);
    let longest = control.apply(BEATS_PARAM, 1000.0).expect("own parameter");
    assert_eq!(longest.phase_step, 1.0 / (32.0 * 60.0 / 128.0 * 48000.0));
    control.set_tempo(0.0);
    assert_eq!(control.settings(), longest);
    assert!(control.apply(7, 1.0).is_none());
    let nan = control.apply(BEATS_PARAM, f64::NAN).expect("own parameter");
    assert!(nan.phase_step.is_nan());
}

#[test]
fn off_is_exactly_the_input_and_a_reset_is_a_fresh_start() {
    let mut used = build(2, FlangerParams::default());
    let dry = noise(4096);
    let mut buf = dry.clone();
    used.1.process(&mut buf, 2);
    assert_eq!(buf, dry);

    used.param(ENABLED_PARAM, 1.0);
    used.1.process(&mut buf, 2);
    assert_ne!(buf, dry);
    used.switch_off();
    // Long enough for the 5 ms ramp to finish.
    let mut ramp = dry.clone();
    used.1.process(&mut ramp, 2);
    assert_ne!(ramp, dry);
    let mut after = dry.clone();
    used.1.process(&mut after, 2);
    assert_eq!(after, dry);

    used.1.reset_state();
    let mut fresh = build(2, FlangerParams::default());
    used.param(ENABLED_PARAM, 1.0);
    fresh.param(ENABLED_PARAM, 1.0);
    let (mut a, mut b) = (dry.clone(), dry);
    used.1.process(&mut a, 2);
    fresh.1.process(&mut b, 2);
    assert_eq!(a, b);
}

#[test]
fn channels_past_its_own_are_left_alone() {
    let mut rig = build(2, FlangerParams::default());
    rig.param(ENABLED_PARAM, 1.0);
    let dry = noise(4 * 1024);
    let mut buf = dry.clone();
    rig.1.process(&mut buf, 4);
    for (got, was) in buf.chunks_exact(4).zip(dry.chunks_exact(4)) {
        assert_eq!(got[2..], was[2..]);
    }
}

#[test]
fn what_cannot_be_built() {
    let params = FlangerParams::default();
    let settings = FlangerControl::new(RATE).settings();
    let short = Flanger::new(RATE, 2, params, settings, vec![0.0; 3]);
    assert_eq!(short.err(), Some(SetupError::MemoryTooSmall));
    let bad = FlangerParams {
        min_delay_ms: -1.0,
        ..params
    };
    let bad = Flanger::new(RATE, 2, bad, settings, vec![0.0; 4096]);
    assert_eq!(bad.err(), Some(SetupError::BadParameter));
}

#[test]
fn processing_does_not_allocate() {
    let mut rig = build(2, FlangerParams::default());
    let mut buf = noise(2048);
    no_alloc::run(|| {
        rig.param(ENABLED_PARAM, 1.0);
        rig.tempo(140.0);
        rig.1.process(&mut buf, 2);
        rig.1.reset_state();
    });
}
