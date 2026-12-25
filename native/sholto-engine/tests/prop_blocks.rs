//! Rendering in one block equals rendering in several, where the engine promises it: everything is set before the first
//! render and then left alone, and nothing in use works by the buffer. Left out, each because the C# does it by the
//! buffer: the beat gate (amendment 24), effect resets, a seek's fade cut by the end of a buffer (oddities.md), a speed change between renders (it ramps over one buffer), an
//! EQ put back to unity (it fades over one buffer), Key lock inside a loop, a loop set ahead of the playhead, and a
//! limiter that is reducing.

mod prop_support;

use proptest::prelude::*;
use sholto_engine::abi::sh_engine_config;

use prop_support::cases;
use prop_support::host::{Audio, DeckNow, Host, Op, Rules};

/// Long enough that no run reaches the end.
const TRACK_FRAMES: u32 = 48_000;
const MOST_FRAMES: u32 = 16_000;

#[derive(Clone, Debug)]
struct DeckSetup {
    stems: bool,
    speed: f32,
    key_lock: bool,
    /// Frames from the start of the track; stems only.
    loop_frames: Option<u64>,
    start_frame: u64,
    gain: f32,
    cue: bool,
    /// `(effect, param, value)`.
    effects: Vec<(u32, u32, f64)>,
}

/// Effect parameters that hold still once set. 0 trim, 1 eq3, 2 echo, 3 roll, 4 crush, 6 reverb, 7 flanger,
/// 8 filtersweep, 9 filter; 100 is the mix.
fn effect() -> impl Strategy<Value = (u32, u32, f64)> {
    prop_oneof![
        (0.0_f64..=0.5).prop_map(|at| (0, 1, at)),
        (0_u32..3, 0.0_f64..1.0).prop_map(|(band, gain)| (1, band, gain)),
        Just((2, 0, 1.0)),
        (0.125_f64..4.0).prop_map(|beats| (2, 1, beats)),
        Just((3, 0, 1.0)),
        (0.0625_f64..1.0).prop_map(|beats| (3, 1, beats)),
        Just((4, 0, 1.0)),
        (0.0_f64..=1.0).prop_map(|amount| (4, 1, amount)),
        Just((6, 0, 1.0)),
        Just((7, 0, 1.0)),
        Just((8, 0, 1.0)),
        (0.0_f64..=1.0).prop_map(|position| (9, 0, position)),
        (
            prop_oneof![Just(1_u32), Just(2), Just(7), Just(9)],
            0.0_f64..=1.0
        )
            .prop_map(|(effect, mix)| (effect, 100, mix)),
    ]
}

fn deck() -> impl Strategy<Value = DeckSetup> {
    (
        (
            any::<bool>(),
            prop_oneof![Just(1.0_f32), 0.5_f32..2.0, -2.0_f32..2.0],
            any::<bool>(),
            proptest::option::of(256_u64..4000),
        ),
        (
            0_u64..8000,
            0.0_f32..=1.0,
            any::<bool>(),
            proptest::collection::vec(effect(), 0..5),
        ),
    )
        .prop_map(
            |((stems, speed, key_lock, loop_frames), (start_frame, gain, cue, effects))| {
                let loop_frames = loop_frames.filter(|_| stems);
                DeckSetup {
                    stems,
                    speed,
                    key_lock: key_lock && loop_frames.is_none(),
                    // A loop is entered from inside it.
                    start_frame: loop_frames.map_or(start_frame, |length| start_frame % length),
                    loop_frames,
                    gain,
                    cue,
                    effects,
                }
            },
        )
}

fn setup(decks: &[DeckSetup]) -> Vec<Op> {
    let mut ops = Vec::new();
    for (deck, setup) in (0..).zip(decks) {
        // Quiet enough that no chain of effects brings the sum to the limiter.
        if setup.stems {
            let audio = Audio {
                frames: TRACK_FRAMES,
                amplitude: 0.005,
            };
            ops.push(Op::Stems {
                deck,
                stems: [audio; 4],
                now: true,
            });
        } else {
            let audio = Audio {
                frames: TRACK_FRAMES,
                amplitude: 0.02,
            };
            ops.push(Op::Load { deck, audio });
        }
        if let Some(length) = setup.loop_frames {
            ops.push(Op::Loop {
                deck,
                active: true,
                start: 0,
                end: length * 2,
            });
        }
        ops.extend([
            Op::Seek {
                deck,
                sample: setup.start_frame * 2,
            },
            Op::Speed {
                deck,
                speed: setup.speed,
            },
            Op::KeyLock {
                deck,
                on: setup.key_lock,
            },
            Op::MasterGain {
                deck,
                gain: setup.gain,
            },
            Op::Cue {
                deck,
                on: setup.cue,
            },
        ]);
        ops.extend(
            setup
                .effects
                .iter()
                .map(|&(effect, param, value)| Op::EffectParam {
                    deck,
                    effect,
                    param,
                    value,
                }),
        );
        ops.push(Op::Play { deck, on: true });
    }
    ops
}

/// Rendered in one piece first, so that the fade of the opening seek is over before the cuts begin.
const OPENING: u32 = 256;

/// The output as bits, and the decks at the end.
fn render(ops: &[Op], blocks: &[u32], channels: u32) -> (Vec<u32>, Vec<DeckNow>) {
    let config = sh_engine_config {
        max_block_frames: MOST_FRAMES,
        ..Default::default()
    };
    let mut host = Host::new(config, Rules::default()).expect("a valid config");
    for op in ops {
        host.apply(op);
    }
    for &frames in blocks {
        host.apply(&Op::Render { frames, channels });
    }
    let decks = host.decks();
    host.finish();
    // `finish` renders a little more; only what was asked for is compared.
    let asked = blocks.iter().sum::<u32>() as usize * channels as usize;
    let bits = host
        .output
        .iter()
        .take(asked)
        .map(|s| s.to_bits())
        .collect();
    (bits, decks)
}

/// A filter ringing out into silence has its state set to 0 at the end of a buffer once it is small enough
/// (`FlushBelow`), as in the C#, so the very end of a tail does depend on the buffers: 320 dB down.
fn both_inaudible(a: u32, b: u32) -> bool {
    const FLOOR: f32 = 1e-16;
    f32::from_bits(a).abs() < FLOOR && f32::from_bits(b).abs() < FLOOR
}

/// The block lengths: the cuts applied to the whole, in turn, until it is used up.
fn split(total: u32, cuts: &[u32]) -> Vec<u32> {
    let mut left = total;
    let mut blocks = Vec::new();
    for &cut in cuts.iter().cycle() {
        if left == 0 {
            break;
        }
        let frames = cut.min(left);
        blocks.push(frames);
        left -= frames;
    }
    blocks
}

proptest! {
    #![proptest_config(cases())]

    #[test]
    fn one_block_equals_several(
        decks in proptest::collection::vec(deck(), 1..=2),
        total in 1..=MOST_FRAMES,
        cuts in proptest::collection::vec(1_u32..1500, 1..12),
        channels in prop_oneof![Just(2_u32), Just(4_u32)],
    ) {
        let ops = setup(&decks);
        let whole = render(&ops, &[OPENING, total], channels);
        let mut cut = vec![OPENING];
        cut.extend(split(total, &cuts));
        let pieces = render(&ops, &cut, channels);
        let differs = whole.0.iter().zip(&pieces.0).position(|(&a, &b)| a != b && !both_inaudible(a, b));
        prop_assert_eq!((whole.0.len(), differs), (pieces.0.len(), None), "first difference");
        prop_assert_eq!(whole.1, pieces.1);
    }
}
