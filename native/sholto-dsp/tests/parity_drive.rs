//! `GainStaging/EffectDriveReferenceTests.cs`.

mod parity_support;

use parity_support::Fx;

const REFERENCE: f32 = std::f32::consts::FRAC_1_SQRT_2;

fn hot(count: usize) -> Vec<f32> {
    let part = |hz: f32, f: usize| (2.0 * std::f32::consts::PI * hz * f as f32 / 48_000.0).sin();
    (0..count)
        .flat_map(|f| [0.9 * part(180.0, f) + 0.3 * part(2500.0, f); 2])
        .collect()
}

/// An effect at the old level, fed r·x, against the new one fed x and scaled by r.
fn assert_same_sound(id: &str, id_param: u32, value: f64) {
    let mut old = Fx::with_drive(id, 1.0);
    let mut now = Fx::with_drive(id, REFERENCE);
    old.set(id_param, value);
    now.set(id_param, value);
    let mut x = hot(9600);
    let mut old_in: Vec<f32> = x.iter().map(|s| s * REFERENCE).collect();
    for (a, b) in old_in.chunks_mut(960).zip(x.chunks_mut(960)) {
        old.process(a);
        now.process(b);
    }
    let (mut worst, mut peak) = (0.0_f64, 0.0_f64);
    for (new, was) in x.iter().zip(&old_in) {
        worst = worst.max(f64::from((new * REFERENCE - was).abs()));
        peak = peak.max(f64::from(was.abs()));
    }
    let db = 20.0 * (worst / peak).log10();
    assert!(db < -100.0, "{id}: difference {db} dB below the signal");
}

#[test]
fn the_color_filter_sounds_as_it_did_at_the_old_level() {
    assert_same_sound("filter", 0, f64::from(0.15_f32));
}

#[test]
fn crush_sounds_as_it_did_at_the_old_level() {
    assert_same_sound("crush", 0, 1.0);
}

#[test]
fn the_effect_drive_reference_is_the_old_pan_stage() {
    assert_eq!(parity_support::DEFAULT_REFERENCE, 0.5_f64.sqrt() as f32);
}
