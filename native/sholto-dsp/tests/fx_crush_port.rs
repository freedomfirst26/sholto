//! Crush: the reference vectors, the parameter table, the branches the vectors may not reach, and no allocation.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod r5_support;

use r5_support::{RATE, Rig};
use sholto_dsp::Effect;
use sholto_dsp::fx::crush::{AMOUNT_PARAM, Crush, CrushControl, ENABLED_PARAM, ID, PARAMS};
use sholto_dsp::fx::stage::OutputStage;

fn build_sound(channels: usize, reference: f32) -> (CrushControl, Crush<Vec<f32>>) {
    let control = CrushControl::default();
    let held = vec![f32::NAN; Crush::<Vec<f32>>::held_len(channels)];
    let sound = Crush::new(RATE, channels, reference, control.settings(), held).unwrap();
    (control, sound)
}

fn order(control: &mut CrushControl, sound: &mut Crush<Vec<f32>>, id: u32, value: f64) {
    if let Some(settings) = control.apply(id, value) {
        sound.set(settings);
    }
}

struct Whole {
    control: CrushControl,
    sound: Crush<Vec<f32>>,
    stage: OutputStage<Vec<f32>>,
}

impl Rig for Whole {
    fn set_param(&mut self, id: u32, value: f64) {
        if !r5_support::set_mix(&mut self.stage, id, value) {
            order(&mut self.control, &mut self.sound, id, value);
        }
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
fn matches_the_reference_vectors_within_level_c() {
    r5_support::run_vectors("fx-crush", Some(1e-4), |setup| {
        let channels = setup["channels"].as_u64().unwrap() as usize;
        let reference = setup["inputReference"].as_f64().unwrap() as f32;
        let (control, sound) = build_sound(channels, reference);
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
    let (mut control, mut sound) = build_sound(2, 1.0);
    order(&mut control, &mut sound, ENABLED_PARAM, 1.0);
    let mut buf = vec![0.5_f32; 2048];
    no_alloc::run(|| {
        sound.process(&mut buf, 2);
        sound.reset_state();
    });
}

fn tone(frames: usize) -> Vec<f32> {
    (0..frames)
        .map(|i| 0.5 * (i as f32 * 0.0576).sin())
        .collect()
}

#[test]
fn off_it_leaves_the_buffer_alone_and_on_it_holds_then_releases_to_dry() {
    let (mut control, mut sound) = build_sound(1, 1.0);
    let mut buf = tone(512);
    sound.process(&mut buf, 1);
    assert_eq!(buf, tone(512));

    order(&mut control, &mut sound, AMOUNT_PARAM, 1.0);
    order(&mut control, &mut sound, ENABLED_PARAM, 1.0);
    let mut settle = tone(24_000);
    sound.process(&mut settle, 1);
    let mut held = tone(4800);
    sound.process(&mut held, 1);
    // `input + (held - input)` can land one step off the held value, so compare closely rather than by bits.
    let repeats = held
        .windows(2)
        .filter(|w| (w[0] - w[1]).abs() < 1e-6)
        .count();
    assert!(repeats > 4800 * 8 / 10, "{repeats} repeated samples");
    // 3 bits: every level is a multiple of a quarter.
    assert!(
        held.iter()
            .all(|s| (s * 4.0 - (s * 4.0).round()).abs() < 1e-5)
    );

    order(&mut control, &mut sound, ENABLED_PARAM, 0.0);
    let mut released = tone(9600);
    sound.process(&mut released, 1);
    assert_eq!(released[4800..], tone(9600)[4800..]);
}

#[test]
fn amount_is_held_to_its_range_and_a_not_a_number_is_ignored() {
    let mut control = CrushControl::default();
    assert_eq!(control.apply(AMOUNT_PARAM, 7.0).unwrap().amount_target, 1.0);
    assert_eq!(
        control.apply(AMOUNT_PARAM, -1.0).unwrap().amount_target,
        0.0
    );
    assert!(control.apply(AMOUNT_PARAM, f64::NAN).is_none());
    assert_eq!(control.settings().amount_target, 0.0);
    assert!(control.apply(ENABLED_PARAM, f64::NAN).unwrap().on);
    assert!(!control.reset().on);
}
