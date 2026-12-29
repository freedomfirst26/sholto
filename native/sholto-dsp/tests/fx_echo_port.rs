//! Echo: the reference vectors, the parameter table, the branches the vectors may not reach, and no allocation.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod r5_support;

use r5_support::{RATE, Rig};
use sholto_dsp::Effect;
use sholto_dsp::fx::echo::{BEATS_PARAM, ENABLED_PARAM, Echo, EchoControl, ID, PARAMS};
use sholto_dsp::fx::stage::OutputStage;

fn build_sound(channels: usize) -> (EchoControl, Echo<Vec<f32>>) {
    let control = EchoControl::new(RATE);
    let memory = vec![f32::NAN; Echo::<Vec<f32>>::memory_len(RATE, channels)];
    let sound = Echo::new(RATE, channels, control.settings(), memory).unwrap();
    (control, sound)
}

fn order(control: &mut EchoControl, sound: &mut Echo<Vec<f32>>, id: u32, value: f64) {
    if let Some(settings) = control.apply(id, value) {
        sound.set(settings);
    }
}

struct Whole {
    control: EchoControl,
    sound: Echo<Vec<f32>>,
    stage: OutputStage<Vec<f32>>,
}

impl Rig for Whole {
    fn set_param(&mut self, id: u32, value: f64) {
        if !r5_support::set_mix(&mut self.stage, id, value) {
            order(&mut self.control, &mut self.sound, id, value);
        }
    }

    fn set_tempo(&mut self, bpm: f64) {
        self.sound.set(self.control.set_tempo(bpm));
    }

    fn reset(&mut self) {
        self.sound.set(self.control.reset());
        self.stage.request_reset();
    }

    fn process(&mut self, buf: &mut [f32], channels: usize) {
        self.stage.process(buf, channels, &mut self.sound);
    }
}

#[test]
fn matches_the_reference_vectors_bit_for_bit() {
    r5_support::run_vectors("fx-echo", None, |setup| {
        let channels = setup["channels"].as_u64().unwrap() as usize;
        let (control, sound) = build_sound(channels);
        Box::new(Whole {
            control,
            sound,
            stage: r5_support::stage(channels),
        })
    });
}

#[test]
fn the_parameter_table_is_the_catalogue_s() {
    r5_support::check_catalog(ID, PARAMS);
}

#[test]
fn processing_does_not_allocate() {
    let (mut control, mut sound) = build_sound(2);
    order(&mut control, &mut sound, ENABLED_PARAM, 1.0);
    let mut buf = vec![0.5_f32; 2048];
    no_alloc::run(|| {
        sound.process(&mut buf, 2);
        sound.reset_state();
    });
}

#[test]
fn an_impulse_comes_back_after_the_delay_and_keeps_ringing_once_off() {
    let (mut control, mut sound) = build_sound(1);
    let settings = control.set_tempo(480.0);
    sound.set(settings);
    order(&mut control, &mut sound, BEATS_PARAM, 0.125);
    order(&mut control, &mut sound, ENABLED_PARAM, 1.0);
    let delay = control.settings().delay_samples;
    assert_eq!(delay, 750);

    let mut settle = vec![0.0_f32; 4800];
    sound.process(&mut settle, 1);
    let mut buf = vec![0.0_f32; delay + 1];
    buf[0] = 1.0;
    sound.process(&mut buf, 1);
    assert_eq!(buf[0], 1.0);
    assert_eq!(buf[delay], 0.5);

    // Off: nothing new goes in, the tail stays.
    order(&mut control, &mut sound, ENABLED_PARAM, 0.0);
    let mut tail = vec![0.0_f32; delay];
    sound.process(&mut tail, 1);
    assert_eq!(tail[delay - 1], 0.55 * 0.5);
}

#[test]
fn a_length_is_held_to_its_range_and_a_tempo_of_nothing_is_the_default() {
    let mut control = EchoControl::new(RATE);
    assert_eq!(control.settings().delay_samples, 11_250);
    assert_eq!(
        control.apply(BEATS_PARAM, 100.0).unwrap().delay_samples,
        90_000
    );
    assert_eq!(
        control.apply(BEATS_PARAM, f64::NAN).unwrap().delay_samples,
        1
    );
    control.apply(BEATS_PARAM, 4.0);
    assert_eq!(control.set_tempo(1.0).delay_samples, 191_999);
    assert_eq!(control.set_tempo(f64::NAN).delay_samples, 90_000);
    assert!(control.apply(ENABLED_PARAM, f64::NAN).unwrap().on);
    assert!(control.apply(7, 1.0).is_none());
    assert!(!control.reset().on);
}
