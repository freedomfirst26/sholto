//! `fx-trim`. Level A up to the first knob position above the centre, level C from there.

mod fx_r4_support;

use fx_r4_support::{CLOSE, EXACT, check_catalogue, number, run_effect, unit};
use sholto_dsp::fx::EffectKind;
use sholto_dsp::fx::trim::{DEFAULT_POSITION, POSITION_PARAM, Trim, TrimControl};

#[test]
fn matches_the_vectors() {
    let Some(unit) = unit("fx-trim") else {
        return;
    };
    for case in unit.cases() {
        let mut control = TrimControl::new(number(&case.setup["trimMaxDb"]));
        let mut trim = Trim::new(48_000, control.settings());
        run_effect(
            &case,
            &mut trim,
            |trim, id, value| {
                if let Some(settings) = control.apply(id, value) {
                    trim.set(settings);
                }
            },
            |id, value| {
                if id == POSITION_PARAM && value > DEFAULT_POSITION {
                    CLOSE
                } else {
                    EXACT
                }
            },
            EXACT,
        );
    }
}

#[test]
fn parameters_match_the_catalogue() {
    check_catalogue(EffectKind::Trim);
}
