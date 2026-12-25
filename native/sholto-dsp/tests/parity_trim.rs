//! `Effects/TrimEffectTests.cs`.

mod parity_support;

use parity_support::{Fx, assert_places};
use sholto_dsp::fx::EffectKind;
use sholto_dsp::fx::trim::{AUTO_GAIN_LIMIT_DB, AUTO_GAIN_PARAM, DEFAULT_MAX_DB, POSITION_PARAM};

fn settled_gain(position: f64, auto_gain_db: Option<f64>) -> f64 {
    let mut trim = Fx::new("trim");
    trim.set(POSITION_PARAM, position);
    if let Some(db) = auto_gain_db {
        trim.set(AUTO_GAIN_PARAM, db);
    }
    let mut buffer = vec![1.0_f32; 4800 * 2];
    for _ in 0..4 {
        buffer.fill(1.0);
        trim.process(&mut buffer);
    }
    f64::from(buffer[buffer.len() - 1])
}

#[test]
fn the_deck_chain_starts_with_trim_and_then_the_plain_chain() {
    let ids: Vec<&str> = EffectKind::CHAIN.iter().map(|k| k.id()).collect();
    assert_eq!(&ids[..2], ["trim", "eq3"]);
}

#[test]
fn centre_is_unity_and_leaves_the_buffer_untouched() {
    let mut buffer = [0.37_f32; 256];
    Fx::new("trim").process(&mut buffer);
    assert!(buffer.iter().all(|&s| s == 0.37));
}

#[test]
fn knob_position_maps_to_the_gain() {
    for (position, expected) in [(0.0, 0.0), (0.25, 0.5), (0.5, 1.0), (1.0, 3.98107)] {
        assert_places(expected, settled_gain(position, None), 3);
    }
}

#[test]
fn auto_gain_multiplies_under_the_knob() {
    let cases = [
        (0.5, -6.0, 0.50119),
        (0.5, 6.0, 1.99526),
        (1.0, -6.0, 1.99526),
        (0.25, 0.0, 0.5),
    ];
    for (position, db, expected) in cases {
        assert_places(expected, settled_gain(position, Some(db)), 3);
    }
}

#[test]
fn auto_gain_is_clamped_to_the_guard() {
    let limit = 10_f64.powf(AUTO_GAIN_LIMIT_DB / 20.0);
    assert_places(limit, settled_gain(0.5, Some(60.0)), 2);
}

#[test]
fn the_default_is_twelve_db_of_boost() {
    assert_eq!(DEFAULT_MAX_DB, 12.0);
}
