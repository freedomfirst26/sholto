//! For any run of valid calls: the output is finite and never above the limiter ceiling, every position stays inside
//! its track, a released buffer is not read again, and the same run gives the same bytes.

mod prop_support;

use proptest::prelude::*;
use sholto_engine::abi::sh_engine_config;

use prop_support::host::{Audio, DeckNow, Host, Op, Rules};
use prop_support::{cases, valid_run};

/// The host checks every render (finite, ceiling, positions, nothing dropped) and every released buffer is filled with
/// NaN as it is polled, so a late read fails the same check.
fn play(ops: &[Op]) -> (Vec<u32>, Vec<Vec<DeckNow>>) {
    let mut host =
        Host::new(sh_engine_config::default(), Rules::default()).expect("the default config");
    let mut decks = Vec::new();
    for op in ops {
        host.apply(op);
        if matches!(op, Op::Render { .. }) {
            decks.push(host.decks());
        }
    }
    host.finish();
    let bits = host.output.iter().map(|sample| sample.to_bits()).collect();
    (bits, decks)
}

proptest! {
    #![proptest_config(cases())]

    #[test]
    fn output_is_bounded_positions_stay_inside_and_a_replay_is_identical(ops in valid_run()) {
        let first = play(&ops);
        let second = play(&ops);
        prop_assert!(first.0 == second.0, "the same calls gave other bytes");
        prop_assert_eq!(first.1, second.1);
    }
}

/// The check the properties lean on does notice a not-a-number in what a deck reads.
#[test]
#[should_panic(expected = "not finite")]
fn the_bounded_output_check_sees_a_nan() {
    let mut host =
        Host::new(sh_engine_config::default(), Rules::default()).expect("the default config");
    let audio = Audio {
        frames: 2000,
        amplitude: f32::NAN,
    };
    host.apply(&Op::Load { deck: 0, audio });
    host.apply(&Op::Play { deck: 0, on: true });
    host.apply(&Op::Render {
        frames: 512,
        channels: 2,
    });
}
