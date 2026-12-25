//! What the property tests share: the host of the fuzzer (`native/fuzz/src`), which makes the calls, checks every
//! render and poisons each released buffer, and the strategies for calls with every value in its range.

#![allow(dead_code)]

#[path = "../../../fuzz/src/host.rs"]
pub mod host;
#[path = "../../../fuzz/src/loans.rs"]
pub mod loans;

use proptest::prelude::*;
use sholto_engine::abi::*;

use host::{Audio, Op};

pub const DECKS: u32 = 2;

/// `PROPTEST_CASES` cases (the final pass asks for 10000), or a number that keeps an everyday run short.
pub fn cases() -> ProptestConfig {
    let cases = std::env::var("PROPTEST_CASES")
        .ok()
        .and_then(|text| text.parse().ok())
        .unwrap_or(48);
    ProptestConfig {
        cases,
        ..ProptestConfig::default()
    }
}

fn audio() -> impl Strategy<Value = Audio> {
    (0_u32..6000, 0.0_f32..=1.0).prop_map(|(frames, amplitude)| Audio { frames, amplitude })
}

/// The rows of `sh_effect_params`.
fn effect_rows() -> Vec<sh_effect_param_info> {
    let blank = sh_effect_param_info {
        effect: 0,
        param: 0,
        min: 0.0,
        max: 0.0,
        def: 0.0,
        curve: 0,
    };
    let mut rows = vec![blank; 64];
    let mut total = 0;
    // SAFETY: room for 64 rows.
    let code = unsafe { sh_effect_params(rows.as_mut_ptr(), 64, &mut total) };
    assert_eq!(code, SH_OK);
    rows.truncate(total as usize);
    rows
}

fn effect_param() -> impl Strategy<Value = Op> {
    let rows = proptest::sample::select(effect_rows());
    (0..DECKS, rows, 0.0_f64..=1.0).prop_map(|(deck, row, at)| {
        let value = if row.curve == 2 {
            f64::from(u8::from(at < 0.75))
        } else {
            row.min + (row.max - row.min) * at
        };
        Op::EffectParam {
            deck,
            effect: row.effect,
            param: row.param,
            value,
        }
    })
}

/// One call with a deck that exists and values in their ranges.
pub fn valid_op() -> impl Strategy<Value = Op> {
    let deck = || 0..DECKS;
    let buffers = prop_oneof![
        3 => (deck(), audio()).prop_map(|(deck, audio)| Op::Load { deck, audio }),
        2 => (deck(), proptest::array::uniform4(audio()), any::<bool>())
            .prop_map(|(deck, stems, now)| Op::Stems { deck, stems, now }),
        1 => deck().prop_map(|deck| Op::Unload { deck }),
        2 => (0_u32..40).prop_map(|capacity| Op::Poll { capacity }),
    ];
    let transport = prop_oneof![
        4 => (deck(), prop::bool::weighted(0.8)).prop_map(|(deck, on)| Op::Play { deck, on }),
        2 => (deck(), 0_u64..12_100).prop_map(|(deck, sample)| Op::Seek { deck, sample }),
        3 => (deck(), prop_oneof![Just(1.0_f32), 0.5_f32..2.0, -9.0_f32..9.0])
            .prop_map(|(deck, speed)| Op::Speed { deck, speed }),
        1 => (deck(), 0.5_f32..2.0).prop_map(|(deck, speed)| Op::TempoSpeed { deck, speed }),
        1 => (deck(), any::<bool>()).prop_map(|(deck, on)| Op::KeyLock { deck, on }),
        2 => (deck(), prop::bool::weighted(0.8), 0_u64..6000, 1_u64..3000).prop_map(
            |(deck, active, start, length)| Op::Loop {
                deck,
                active,
                start: start * 2,
                end: (start + length) * 2,
            }
        ),
    ];
    let desk = prop_oneof![
        (deck(), 0_u32..4, 0.0_f32..=1.0).prop_map(|(deck, stem, gain)| Op::StemGain {
            deck,
            stem,
            gain
        }),
        (deck(), 0.0_f32..=1.0).prop_map(|(deck, gain)| Op::MasterGain { deck, gain }),
        (deck(), any::<bool>()).prop_map(|(deck, on)| Op::Cue { deck, on }),
        any::<bool>().prop_map(|on| Op::MasterCue { on }),
        (any::<bool>(), 0.0_f32..=1.0, 0.0_f32..=1.0)
            .prop_map(|(set, cue, master)| Op::HeadphoneMix { set, cue, master }),
        any::<bool>().prop_map(|on| Op::TapArm { on }),
        (0_u32..3000).prop_map(|frames| Op::TapRead { frames }),
    ];
    let effects = prop_oneof![
        8 => effect_param(),
        1 => (deck(), 60.0_f64..200.0).prop_map(|(deck, bpm)| Op::EffectTempo { deck, bpm }),
        1 => (deck(), any::<bool>(), -5.0_f64..5.0, 0.2_f64..1.5).prop_map(
            |(deck, has_grid, anchor_sec, beat_period_sec)| Op::Grid {
                deck,
                has_grid,
                anchor_sec,
                beat_period_sec,
            }
        ),
        1 => (deck(), prop_oneof![Just(SH_ALL_EFFECTS), 0..SH_EFFECT_COUNT])
            .prop_map(|(deck, effect)| Op::ResetEffect { deck, effect }),
    ];
    let render = (0_u32..2400, prop_oneof![Just(2_u32), Just(4_u32)])
        .prop_map(|(frames, channels)| Op::Render { frames, channels });
    prop_oneof![
        3 => buffers,
        4 => transport,
        2 => desk,
        3 => effects,
        5 => render,
    ]
}

/// A run that starts with two loaded, playing decks, so that most of it makes sound.
pub fn valid_run() -> impl Strategy<Value = Vec<Op>> {
    (
        audio(),
        proptest::array::uniform4(audio()),
        proptest::collection::vec(valid_op(), 1..60),
    )
        .prop_map(|(track, stems, rest)| {
            let mut ops = vec![
                Op::Load {
                    deck: 0,
                    audio: track,
                },
                Op::Stems {
                    deck: 1,
                    stems,
                    now: false,
                },
                Op::Play { deck: 0, on: true },
                Op::Play { deck: 1, on: true },
            ];
            ops.extend(rest);
            ops
        })
}
