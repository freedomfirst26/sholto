//! Trans: the reference vectors, the parameter table, the branches the vectors may not reach, and no allocation.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod r5_support;

use r5_support::{RATE, Rig};
use sholto_dsp::Effect;
use sholto_dsp::fx::stage::OutputStage;
use sholto_dsp::fx::trans::{
    BEATS_PARAM, DEFAULT_GRID, ENABLED_PARAM, ID, PARAMS, Trans, TransClock, TransControl,
};

fn order(control: &mut TransControl, sound: &mut Trans, id: u32, value: f64) {
    if let Some(settings) = control.apply(id, value) {
        sound.set(settings);
    }
}

struct Whole {
    control: TransControl,
    sound: Trans,
    stage: OutputStage<Vec<f32>>,
}

impl Rig for Whole {
    fn set_param(&mut self, id: u32, value: f64) {
        if !r5_support::set_mix(&mut self.stage, id, value) {
            order(&mut self.control, &mut self.sound, id, value);
        }
    }

    fn set_grid(&mut self, anchor_sec: Option<f64>, beat_period_sec: f64) {
        self.sound
            .set(self.control.set_grid(anchor_sec, beat_period_sec));
    }

    fn set_clock(&mut self, position_frames: i64, speed: f32) {
        self.sound.set_clock(Some(TransClock {
            position_frames,
            speed,
        }));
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
    r5_support::run_vectors("fx-trans", None, |setup| {
        let channels = setup["channels"].as_u64().unwrap() as usize;
        let control = TransControl::default();
        let mut sound = Trans::new(RATE, control.settings());
        if setup["clock"].as_bool().unwrap() {
            // What the C# delegates answer before the first set_clock.
            sound.set_clock(Some(TransClock {
                position_frames: 0,
                speed: 1.0,
            }));
        }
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
    let mut control = TransControl::default();
    let mut sound = Trans::new(RATE, control.settings());
    order(&mut control, &mut sound, ENABLED_PARAM, 1.0);
    let mut buf = vec![0.5_f32; 2048];
    no_alloc::run(|| {
        sound.process(&mut buf, 2);
        sound.reset_state();
    });
}

#[test]
fn locked_to_the_grid_it_is_open_for_the_first_half_of_each_cycle() {
    let mut control = TransControl::default();
    let mut sound = Trans::new(RATE, control.settings());
    sound.set(control.set_grid(Some(0.1), 0.5));
    order(&mut control, &mut sound, BEATS_PARAM, 1.0);
    order(&mut control, &mut sound, ENABLED_PARAM, 1.0);

    let total = RATE as usize * 2;
    let mut output = vec![1.0_f32; total];
    let mut end = 0_i64;
    for buf in output.chunks_mut(437) {
        end += buf.len() as i64;
        sound.set_clock(Some(TransClock {
            position_frames: end,
            speed: 1.0,
        }));
        sound.process(buf, 1);
    }

    let at = |sec: f64| output[(sec * f64::from(RATE)) as usize];
    assert_eq!(at(0.15), 1.0);
    assert_eq!(at(0.3), 1.0);
    assert_eq!(at(0.4), 0.0);
    assert_eq!(at(0.55), 0.0);
    assert_eq!(at(0.7), 1.0);
    assert_eq!(at(1.5), 0.0);

    // Released, it ramps open and stays out of the way.
    order(&mut control, &mut sound, ENABLED_PARAM, 0.0);
    let mut after = vec![1.0_f32; 2400];
    sound.process(&mut after, 1);
    assert_eq!(after[2399], 1.0);
}

#[test]
fn off_it_passes_through_and_lengths_and_grids_fall_back() {
    let mut control = TransControl::default();
    let mut sound = Trans::new(RATE, control.settings());
    let mut buf = vec![0.25_f32; 4800];
    sound.process(&mut buf, 2);
    assert!(buf.iter().all(|&s| s == 0.25));

    assert_eq!(control.apply(BEATS_PARAM, 100.0).unwrap().beats, 1.0);
    assert_eq!(control.apply(BEATS_PARAM, 0.0).unwrap().beats, 0.0625);
    assert_eq!(control.apply(BEATS_PARAM, f64::NAN).unwrap().beats, 0.25);
    assert_eq!(control.set_grid(None, 0.5).grid, DEFAULT_GRID);
    assert_eq!(control.set_grid(Some(1.0), 0.0).grid, DEFAULT_GRID);
    assert_eq!(control.set_grid(Some(1.0), f64::NAN).grid, DEFAULT_GRID);
}
