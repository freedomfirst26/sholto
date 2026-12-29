//! Twins of `GainStaging/GainStagingClipTests.cs`, `GainStagingLevelTests.cs` and `GainStagingOptionsTests.cs`, through
//! `sh_render`.

mod engine_support;
mod parity_support;

use engine_support::*;
use parity_support::*;
use sholto_engine::abi::*;

const TRIM: u32 = 0;
const TRIM_POSITION: u32 = 1;
const EQ: u32 = 1;

/// `LivePathRig.Deck`: a playing deck, fader up, on four seconds of a sine on both channels.
fn tone_deck(engine: &mut Engine, deck: u32, hz: f64, source_dbfs: f64) {
    let amplitude = 10_f64.powf(source_dbfs / 20.0);
    engine.load(deck, sine(4 * RATE, hz, amplitude));
    engine.play(deck, true);
}

/// Two full-scale decks with Trim +12 dB, every EQ band +6 dB, both cued, MASTER CUE on and the phones on both sides.
fn render_hot(config: sh_engine_config, channels: usize, frames: usize) -> Vec<f32> {
    let mut engine = Engine::with(config);
    for (deck, hz) in [(0, 1000.0), (1, 1250.0)] {
        tone_deck(&mut engine, deck, hz, 0.0);
        engine.effect(deck, TRIM, TRIM_POSITION, 1.0);
        for band in 0..3 {
            // The knob at 1.0 is a gain of 2.
            engine.effect(deck, EQ, band, 2.0);
        }
        set_cue(&engine, deck);
    }
    set_master_cue(&engine, true);
    set_headphone_mix(&engine, Some((1.0, 1.0)));
    render_blocks(&engine, channels, frames, 960)
}

fn peak_dbfs(buffer: &[f32], channels: usize, index: usize) -> f64 {
    let peak = channel(buffer, channels, index)
        .iter()
        .fold(0.0_f32, |p, s| p.max(s.abs()));
    20.0 * f64::from(peak).log10()
}

fn assert_under_the_limit(buffer: &[f32]) {
    let limit = 10_f64.powf(-0.3 / 20.0) as f32;
    if let Some(over) = buffer.iter().find(|s| s.abs() > limit) {
        panic!("{over} over -0.3 dBFS");
    }
}

#[test]
fn two_hot_decks_never_exceed_minus_0_3_dbfs_on_either_bus() {
    let buffer = render_hot(sh_engine_config::default(), 4, RATE * 2);
    // Without the limiter: ch1 reaches about +18 dBFS, under the raised ceiling.
    let unlimited = sh_engine_config {
        limiter_ceiling_db: 24.0,
        limiter_lookahead_ms: 0.0,
        ..Default::default()
    };
    let raw = render_hot(unlimited, 4, RATE * 2);

    assert_under_the_limit(&buffer);
    assert!(
        peak_dbfs(&raw, 4, 0) > 6.0,
        "the scenario must be hot enough to need the limiter"
    );
    // Limited, not muted: the master still sits right under the ceiling.
    assert!(peak_dbfs(&buffer, 4, 0) > -1.5);
}

#[test]
fn a_stereo_device_is_limited_too() {
    assert_under_the_limit(&render_hot(sh_engine_config::default(), 2, RATE));
}

/// One 1 kHz deck through the default staging; the last 4800 frames of 9600.
fn level_render(source_dbfs: f64, cue: bool, channels: usize) -> Vec<f32> {
    let mut engine = Engine::new();
    tone_deck(&mut engine, 0, 1000.0, source_dbfs);
    if cue {
        set_cue(&engine, 0);
    }
    let buffer = render_blocks(&engine, channels, 9600, 960);
    buffer[buffer.len() - 4800 * channels..].to_vec()
}

#[test]
fn a_deck_at_trim_centre_reaches_master_at_its_level_plus_the_headroom() {
    for source_dbfs in [-20.0, -6.0, 0.0] {
        let buffer = level_render(source_dbfs, false, 4);
        let master = dbfs(&buffer, 4, 0, 1000.0);
        assert_places(source_dbfs - 6.0, master, 2);
        assert_places(master, dbfs(&buffer, 4, 1, 1000.0), 6);
    }
}

#[test]
fn a_cued_deck_reaches_the_phones_at_the_same_level_as_the_master() {
    let buffer = level_render(-20.0, true, 4);
    let phones = dbfs(&buffer, 4, 2, 1000.0);
    assert_places(-26.0, phones, 2);
    assert_places(dbfs(&buffer, 4, 0, 1000.0), phones, 6);
}

#[test]
fn a_stereo_device_plays_the_same_level() {
    assert_places(-26.0, dbfs(&level_render(-20.0, false, 2), 2, 0, 1000.0), 2);
}

/// The C# compares Bench's render with the live device's; here both are `sh_render`, so two engines are compared.
#[test]
fn two_engines_render_the_same_samples() {
    assert!(level_render(-3.0, false, 2) == level_render(-3.0, false, 2));
}

#[test]
fn the_default_config_is_the_designed_staging() {
    let config = sh_engine_config::default();
    assert_eq!(config.headroom_gain, 10.0_f64.powf(-6.0 / 20.0) as f32);
    assert_eq!(config.limiter_ceiling_db, -1.0);
    assert_eq!(config.limiter_lookahead_ms, 1.5);
    assert_eq!(config.limiter_release_ms, 80.0);
    assert_places(0.5_f64.sqrt(), config.options.drive_reference, 15);
}

#[test]
fn timing_is_on_by_default_with_quarter_millisecond_buckets() {
    let options = sh_options::default();
    assert_eq!(options.timing_enabled, 1);
    assert_eq!(options.timing_late_multiple, 3.0);
    assert_eq!(options.timing_bucket_width_ms, 0.25);
    // 50 ms for callbacks and 100 ms for gaps.
    assert_eq!(options.timing_callback_bucket_count, 200);
    assert_eq!(options.timing_gap_bucket_count, 400);
}
