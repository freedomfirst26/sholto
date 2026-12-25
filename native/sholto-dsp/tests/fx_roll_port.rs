//! Roll: the reference vectors, the parameter table, the branches the vectors may not reach, and no allocation.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod r5_support;

use r5_support::{RATE, Rig};
use sholto_dsp::Effect;
use sholto_dsp::fx::roll::{BEATS_PARAM, ENABLED_PARAM, ID, PARAMS, Roll, RollControl};
use sholto_dsp::fx::stage::OutputStage;

fn build_sound(channels: usize) -> (RollControl, Roll<Vec<f32>>) {
    let control = RollControl::new(RATE);
    let memory = vec![f32::NAN; Roll::<Vec<f32>>::memory_len(RATE, channels)];
    let sound = Roll::new(RATE, channels, control.settings(), memory).unwrap();
    (control, sound)
}

fn order(control: &mut RollControl, sound: &mut Roll<Vec<f32>>, id: u32, value: f64) {
    if let Some(settings) = control.apply(id, value) {
        sound.set(settings);
    }
}

struct Whole {
    control: RollControl,
    sound: Roll<Vec<f32>>,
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
    r5_support::run_vectors("fx-roll", None, |setup| {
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

fn ramp(from: usize, frames: usize) -> Vec<f32> {
    (from..from + frames).map(|i| i as f32 * 1e-5).collect()
}

#[test]
fn held_it_repeats_the_first_slice_retimes_at_once_and_lets_go_to_the_input() {
    let (mut control, mut sound) = build_sound(1);
    sound.set(control.set_tempo(480.0));
    order(&mut control, &mut sound, ENABLED_PARAM, 1.0);
    let period = control.settings().period_samples;
    assert_eq!(period, 1500);

    let mut buf = ramp(0, period * 4);
    sound.process(&mut buf, 1);
    // Fully wet after the ramp: each pass is the one before it.
    assert_eq!(buf[period * 2..period * 3], buf[period * 3..]);

    order(&mut control, &mut sound, BEATS_PARAM, 0.125);
    let shorter = control.settings().period_samples;
    let mut retimed = ramp(period * 4, shorter * 3);
    sound.process(&mut retimed, 1);
    assert_eq!(retimed[shorter..shorter * 2], retimed[shorter * 2..]);

    order(&mut control, &mut sound, ENABLED_PARAM, 0.0);
    let mut released = ramp(0, 9600);
    sound.process(&mut released, 1);
    assert_eq!(released[4800..], ramp(4800, 4800)[..]);
}
