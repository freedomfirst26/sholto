//! `fx-eq`. Level A.

mod fx_r4_support;

use fx_r4_support::{EXACT, check_catalogue, run_effect, unit};
use sholto_dsp::fx::EffectKind;
use sholto_dsp::fx::eq::{Eq, EqControl};

#[test]
fn matches_the_vectors() {
    let Some(unit) = unit("fx-eq") else {
        return;
    };
    for case in unit.cases() {
        let mut control = EqControl::default();
        let state = vec![0.0; Eq::<Vec<f32>>::state_len(case.channels)];
        let mut eq = Eq::new(48_000, case.channels, control.settings(), state).expect("eq");
        run_effect(
            &case,
            &mut eq,
            |eq, id, value| {
                if let Some(settings) = control.apply(id, value) {
                    eq.set(settings);
                }
            },
            |_, _| EXACT,
            EXACT,
        );
    }
}

#[test]
fn parameters_match_the_catalogue() {
    check_catalogue(EffectKind::Eq);
}
