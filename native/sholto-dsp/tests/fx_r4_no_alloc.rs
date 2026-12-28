//! The stage, trim, EQ and colour filter allocate nothing while processing.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use sholto_dsp::Effect;
use sholto_dsp::fx::color_filter::{ColorFilter, ColorFilterControl};
use sholto_dsp::fx::eq::{Eq, EqControl, EqSettings};
use sholto_dsp::fx::stage::{OutputStage, SCRATCH_FRAMES};
use sholto_dsp::fx::trim::{Trim, TrimSettings};

fn drive(stage: &mut OutputStage<Vec<f32>>, effect: &mut dyn Effect, buf: &mut [f32]) {
    stage.process(buf, 2, effect);
    stage.set_mix(0.5);
    stage.process(buf, 2, effect);
    stage.request_reset();
    stage.process(buf, 2, effect);
    stage.set_mix(0.0);
    stage.process(buf, 2, effect);
    stage.process(buf, 2, effect);
}

#[test]
fn processing_does_not_allocate() {
    let dry = || vec![0.0; 2 * SCRATCH_FRAMES];
    let mut stages: Vec<_> = (0..3)
        .map(|_| OutputStage::new(48_000, 2, dry()).unwrap())
        .collect();
    let mut trim = Trim::new(48_000, TrimSettings { target_gain: 2.0 });
    let mut control = EqControl::default();
    let mut eq = Eq::new(48_000, 2, control.settings(), vec![0.0; 32]).unwrap();
    let mut filter_control = ColorFilterControl::new(48_000);
    let coeffs = filter_control.apply(0, 0.2).unwrap();
    let mut filter = ColorFilter::new(2, 0.7, coeffs, vec![0.0; 4]).unwrap();
    let mut buf = vec![0.25; 2 * 1_024];

    no_alloc::run(|| {
        drive(&mut stages[0], &mut trim, &mut buf);
        eq.set(EqSettings {
            gains: [0.0, 1.0, 2.0],
        });
        drive(&mut stages[1], &mut eq, &mut buf);
        if let Some(settings) = control.apply(0, 0.5) {
            eq.set(settings);
        }
        eq.process(&mut buf, 2);
        drive(&mut stages[2], &mut filter, &mut buf);
    });
}
