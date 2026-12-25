//! `Effects/SwitchedEffectOutputPinTests.cs` and `Effects/DeckEffectOutputPinTests.cs`: the C# engine's own pinned
//! outputs, so nothing here may be re-captured. Like the C#, they rest on glibc's maths library.
#![cfg(target_os = "linux")]

#[path = "parity_support/filter_samples.rs"]
mod filter_samples;
mod parity_support;

use filter_samples::FILTER_SAMPLES;
use parity_support::{DotNetRandom, Fnv, Fx, SR, frames, noise_frames, tone};
use sholto_dsp::fx::{MIX_PARAM_ID, trim};

#[test]
fn the_noise_generator_is_dotnet_s_seeded_random() {
    let mut rng = DotNetRandom::new(0);
    assert!((rng.next_double() - 0.726_243_269_967_959_8).abs() < 1e-15);
}

#[test]
fn output_through_a_press_a_retime_a_release_and_a_reset_is_pinned() {
    const SEED: i32 = 20_261_223;
    let cases: [(&str, u64); 8] = [
        ("echo", 0xE60A_9004_2402_5B8C),
        ("roll", 0x7938_D61E_661F_338C),
        ("crush", 0xA64C_6475_9BCA_F395),
        ("trans", 0x1C87_63A8_F4C7_8936),
        ("reverb", 0x5A59_084B_E559_9802),
        ("flanger", 0x3BE2_3294_7DEF_3EF6),
        ("filtersweep", 0xB1E4_2812_8C11_A989),
        ("trim", 0x6AA7_A744_19E2_0C6B),
    ];
    for (id, expected) in cases {
        let mut fx = Fx::new(id);
        let mut hash = Fnv::default();
        let mut part = 0;
        let mut run = |fx: &mut Fx, seconds: f64, block: usize| {
            let input = noise_frames(frames(seconds), SEED + part, 0.3);
            part += 1;
            hash.add(&fx.run(&input, block));
        };
        // TRIM has no switch: "on" is the knob up, "off" the knob at its centre.
        let switch = |fx: &mut Fx, on: bool| {
            if id == "trim" {
                let position = if on { 0.8 } else { trim::DEFAULT_POSITION };
                fx.set(trim::POSITION_PARAM, position);
            } else {
                fx.set(0, if on { 1.0 } else { 0.0 });
            }
        };
        fx.set_tempo(125.0);
        switch(&mut fx, true);
        run(&mut fx, 1.0, 480);
        let amount = match id {
            "echo" => 0.25,
            "roll" | "trans" => 0.125,
            "crush" => 0.9,
            "reverb" => 2.0,
            "trim" => 0.2,
            _ => 1.0,
        };
        fx.set(1, amount);
        fx.set_tempo(140.0);
        run(&mut fx, 0.5, 1024);
        switch(&mut fx, false);
        run(&mut fx, 0.5, 1024);
        switch(&mut fx, true);
        run(&mut fx, 0.2, 64);
        fx.set(MIX_PARAM_ID, 0.4);
        run(&mut fx, 0.1, 64);
        fx.request_reset();
        run(&mut fx, 0.2, 64);
        assert_eq!(hash.0, expected, "{id}: actual {:#018X}", hash.0);
    }
}

/// The scenario of `DeckEffectOutputPinTests`, handing every output sample to `sink`.
fn mix_and_reset_scenario(id: &str, mut sink: impl FnMut(&[f32])) {
    let secs = |s: f64| (s * SR as f64) as usize;
    // These pins were captured with a drive reference of 1.
    let mut fx = Fx::with_drive(id, 1.0);
    let value = match id {
        "eq3" => 0.0,
        "filter" => 0.1,
        _ => 1.0,
    };
    let mut cursor = 0;
    let mut run = |fx: &mut Fx, count: usize, block: usize| {
        sink(&fx.feed(count, tone, &mut cursor, block));
    };

    fx.set(0, value);
    run(&mut fx, secs(0.5), 64);

    fx.set(MIX_PARAM_ID, 0.3);
    run(&mut fx, 2 * 64, 64);
    fx.request_reset(); // mid-ramp
    fx.set(0, value);
    run(&mut fx, secs(0.05) - 2 * 64, 64);

    fx.set(MIX_PARAM_ID, 0.0);
    run(&mut fx, secs(0.1), 64);

    fx.set(MIX_PARAM_ID, 1.0);
    run(&mut fx, secs(0.1), 1024);

    fx.request_reset(); // the fade reaches 0 mid-buffer
    fx.set(0, value);
    run(&mut fx, secs(0.1), 1024);
}

#[test]
fn chain_effect_output_through_mix_and_reset_is_pinned() {
    for (id, expected) in [
        ("eq3", 0xF2E2_CA0A_AA5E_E225_u64),
        ("echo", 0x2D19_C05F_64FD_C9F1),
        ("roll", 0x49B7_11E5_BC32_1881),
    ] {
        let mut hash = Fnv::default();
        mix_and_reset_scenario(id, |out| hash.add(out));
        assert_eq!(hash.0, expected, "{id}: actual {:#018X}", hash.0);
    }
}

#[test]
fn the_color_filter_through_mix_and_reset_matches_the_pinned_samples() {
    let mut every_nth = Vec::new();
    let mut index = 0_usize;
    mix_and_reset_scenario("filter", |out| {
        for &sample in out {
            if index.is_multiple_of(101) {
                every_nth.push(sample);
            }
            index += 1;
        }
    });
    assert_eq!(every_nth.len(), FILTER_SAMPLES.len());
    for (i, (actual, expected)) in every_nth.iter().zip(FILTER_SAMPLES).enumerate() {
        let off = (actual - expected).abs();
        assert!(off <= 1e-4, "sample {i}: {actual} against {expected}");
    }
}
