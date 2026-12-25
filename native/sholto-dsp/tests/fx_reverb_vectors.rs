#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod r6_common;

use r6_common::{RATE, Rig, pad};
use sholto_dsp::fx::reverb::*;
use sholto_dsp::{Effect, SetupError};

struct ReverbRig(ReverbControl, Reverb<Vec<f32>>);

impl Rig for ReverbRig {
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

fn build(channels: usize, params: ReverbParams) -> ReverbRig {
    let control = ReverbControl::new(RATE, channels, params);
    let memory = vec![9.0; Reverb::<Vec<f32>>::memory_len(RATE, channels)];
    let reverb = Reverb::new(RATE, channels, params, control.settings(), memory).expect("reverb");
    ReverbRig(control, reverb)
}

fn noise(len: usize) -> Vec<f32> {
    (0..len)
        .map(|i| ((i * 37 % 101) as f32 - 50.0) / 101.0 + 0.001)
        .collect()
}

#[test]
fn vectors() {
    r6_common::run("fx-reverb", 0.0, |setup, channels| {
        let params = ReverbParams {
            min_seconds: pad(setup, "reverbMinSeconds"),
            max_seconds: pad(setup, "reverbMaxSeconds"),
            damping: pad(setup, "reverbDamping"),
            wet_gain: pad(setup, "reverbWetGain"),
            input_gain: pad(setup, "reverbInputGain"),
        };
        Box::new(build(channels, params))
    });
}

#[test]
fn table_and_defaults_are_the_csharp_ones() {
    r6_common::check_catalog(ID, PARAMS);
    let d = ReverbParams::default();
    assert_eq!(
        (
            d.min_seconds,
            d.max_seconds,
            d.damping,
            d.wet_gain,
            d.input_gain
        ),
        (0.3, 12.0, 0.4, 0.35, 0.1)
    );
}

#[test]
fn the_decay_follows_the_tempo_inside_its_bounds() {
    let mut control = ReverbControl::new(RATE, 2, ReverbParams::default());
    assert_eq!(control.decay_seconds(), 1.875);
    control.set_tempo(10_000.0);
    assert_eq!(control.decay_seconds(), 0.3);
    control.set_tempo(1.0);
    assert_eq!(control.decay_seconds(), 12.0);
    control.set_tempo(f64::NAN);
    assert_eq!(control.decay_seconds(), 1.875);
    assert!(control.apply(7, 1.0).is_none());
    let nan = control.apply(BEATS_PARAM, f64::NAN).expect("own parameter");
    assert!(nan.comb_feedback.iter().all(|g| g.is_nan()));
}

#[test]
fn the_tail_rings_after_switching_off_and_a_reset_is_a_fresh_start() {
    let mut used = build(2, ReverbParams::default());
    let dry = noise(4096);
    let mut buf = dry.clone();
    used.1.process(&mut buf, 2);
    assert_eq!(buf, dry, "off from the start adds nothing");

    used.param(ENABLED_PARAM, 1.0);
    used.1.process(&mut buf, 2);
    used.switch_off();
    let mut silence = vec![0.0; 4096];
    used.1.process(&mut silence, 2);
    assert!(silence.iter().any(|&x| x != 0.0));

    used.1.reset_state();
    let mut fresh = build(2, ReverbParams::default());
    used.param(ENABLED_PARAM, 1.0);
    fresh.param(ENABLED_PARAM, 1.0);
    let (mut a, mut b) = (dry.clone(), dry);
    used.1.process(&mut a, 2);
    fresh.1.process(&mut b, 2);
    assert_eq!(a, b);
}

#[test]
fn mono_and_extra_channels() {
    let mut mono = build(1, ReverbParams::default());
    mono.param(ENABLED_PARAM, 1.0);
    let mut buf = noise(4096);
    mono.1.process(&mut buf, 1);
    assert_ne!(buf, noise(4096));

    let mut stereo = build(2, ReverbParams::default());
    stereo.param(ENABLED_PARAM, 1.0);
    let dry = noise(4 * 2048);
    let mut four = dry.clone();
    stereo.1.process(&mut four, 4);
    for (got, was) in four.chunks_exact(4).zip(dry.chunks_exact(4)) {
        assert_eq!(got[2..], was[2..]);
    }
}

#[test]
fn what_cannot_be_built() {
    let params = ReverbParams::default();
    let settings = ReverbControl::new(RATE, 2, params).settings();
    let len = Reverb::<Vec<f32>>::memory_len(RATE, 2);
    let short = Reverb::new(RATE, 2, params, settings, vec![0.0; len - 1]);
    assert_eq!(short.err(), Some(SetupError::MemoryTooSmall));
    let wide = Reverb::new(RATE, 3, params, settings, vec![0.0; len * 2]);
    assert_eq!(wide.err(), Some(SetupError::BadParameter));
    let crossed = ReverbParams {
        min_seconds: 13.0,
        ..params
    };
    let crossed = Reverb::new(RATE, 2, crossed, settings, vec![0.0; len]);
    assert_eq!(crossed.err(), Some(SetupError::BadParameter));
}

#[test]
fn processing_does_not_allocate() {
    let mut rig = build(2, ReverbParams::default());
    let mut buf = noise(2048);
    no_alloc::run(|| {
        rig.param(ENABLED_PARAM, 1.0);
        rig.tempo(140.0);
        rig.1.process(&mut buf, 2);
        rig.1.reset_state();
    });
}
