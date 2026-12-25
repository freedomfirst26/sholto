//! `StemMixSimdTests.cs`, with its own signal (`System.Random(145)` over several orders of magnitude).

mod parity_support;
mod source_support;

use parity_support::DotNetRandom;
use source_support::{Rig, Stems};

const TRACK_FRAMES: usize = 4096;
/// Frames under test, frames read first (so that the read starts mid-vector in the source).
const LENGTHS: [(usize, usize); 9] = [
    (1, 0),
    (7, 0),
    (8, 0),
    (513, 0),
    (1024, 0),
    (1, 3),
    (7, 5),
    (513, 3),
    (1031, 1),
];

fn stems() -> Stems {
    let mut rng = DotNetRandom::new(145);
    Stems(std::array::from_fn(|_| {
        (0..TRACK_FRAMES * 2)
            .map(|_| {
                let x = rng.next_double() * 2.0 - 1.0;
                let exponent = (rng.next_double() * 6.0) as i32 - 4;
                (x * 10_f64.powi(exponent)) as f32
            })
            .collect()
    }))
}

fn assert_sum(stems: &Stems, gains: Option<[f32; 4]>) {
    for (frames, skip) in LENGTHS {
        let mut rig = Rig::new();
        rig.deck.load(stems.samples() as u64);
        rig.switch_now(stems);
        for (stem, gain) in gains.into_iter().flatten().enumerate() {
            rig.deck.set_stem_gain(stem, gain);
        }
        if skip > 0 {
            rig.stems(stems, skip);
        }
        let (written, out) = rig.stems(stems, frames);
        assert_eq!(written, frames);
        let [a, b, c, d] = stems.slices();
        for (i, sample) in out.iter().enumerate() {
            let k = skip * 2 + i;
            let expected = match gains {
                Some([g0, g1, g2, g3]) => a[k] * g0 + b[k] * g1 + c[k] * g2 + d[k] * g3,
                None => a[k] + b[k] + c[k] + d[k],
            };
            assert_eq!(
                sample.to_bits(),
                expected.to_bits(),
                "sample {i} of {frames} after {skip}"
            );
        }
    }
}

#[test]
fn the_unity_gain_sum_matches_the_scalar_sum_bit_for_bit() {
    assert_sum(&stems(), None);
}

#[test]
fn the_gained_sum_matches_the_scalar_sum_bit_for_bit() {
    assert_sum(&stems(), Some([0.3, 1.7, 0.0001, 0.9]));
}
