//! `fx-color-filter`. Level C.

mod fx_r4_support;

use fx_r4_support::{CLOSE, check_catalogue, number, run_effect, unit};
use sholto_dsp::fx::EffectKind;
use sholto_dsp::fx::color_filter::{ColorFilter, ColorFilterControl};

#[test]
fn matches_the_vectors() {
    let Some(unit) = unit("fx-color-filter") else {
        return;
    };
    for case in unit.cases() {
        let mut control = ColorFilterControl::new(48_000);
        let reference = number(&case.setup["inputReference"]) as f32;
        let state = vec![0.0; ColorFilter::<Vec<f32>>::state_len(case.channels)];
        let mut filter = ColorFilter::new(case.channels, reference, control.settings(), state)
            .expect("color filter");
        run_effect(
            &case,
            &mut filter,
            |filter, id, value| {
                if let Some(settings) = control.apply(id, value) {
                    filter.set(settings);
                }
            },
            |_, _| CLOSE,
            CLOSE,
        );
    }
}

#[test]
fn parameters_match_the_catalogue() {
    check_catalogue(EffectKind::ColorFilter);
}
