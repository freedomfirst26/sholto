//! StemMixOutputPinTests: the C#'s own FNV-1a hashes over the output bits of two fixed stem scenarios (seek declick,
//! loop-wrap crossfade, varispeed). The same numbers, so this needs no vector files.

mod source_support;

use source_support::*;

const TRACK_FRAMES: usize = 48_000;
const EXPECTED_MIXED: u64 = 0x570D_0EDF_663E_6A7F;
const EXPECTED_SHORT_LOOP: u64 = 0x4FB9_80A7_1394_846C;

fn stems() -> Stems {
    Stems([0, 1, 2, 3].map(|s| {
        (0..TRACK_FRAMES * 2)
            .map(|i| ((i * (s + 3)) % 997) as f32 / 997.0 - 0.5)
            .collect()
    }))
}

struct Fnv(u64);

impl Fnv {
    fn new() -> Self {
        Self(14_695_981_039_346_656_037)
    }

    fn add(&mut self, value: u32) {
        for byte in value.to_le_bytes() {
            self.0 ^= u64::from(byte);
            self.0 = self.0.wrapping_mul(1_099_511_628_211);
        }
    }

    fn reads(&mut self, rig: &mut Rig, stems: &Stems, count: usize) {
        for _ in 0..count {
            let (written, out) = rig.stems(stems, 64);
            // The C# counts samples.
            self.add(written as u32 * 2);
            for sample in &out[..written * 2] {
                self.add(sample.to_bits());
            }
        }
    }
}

#[test]
fn seek_declick_loop_wraps_and_varispeed_produce_the_pinned_output() {
    let stems = stems();
    let mut rig = Rig::new();
    rig.deck.load(stems.samples() as u64);
    for (stem, gain) in [0.5, 1.0, 0.25, 0.75].into_iter().enumerate() {
        rig.deck.set_stem_gain(stem, gain);
    }
    let mut hash = Fnv::new();

    rig.set_loop(&stems, 40_000, 41_200);
    rig.deck.seek(39_000);
    hash.reads(&mut rig, &stems, 80);
    rig.deck.set_speed(1.37);
    hash.reads(&mut rig, &stems, 40);
    rig.deck.seek(60_000); // past loop-out: carried back into the loop
    hash.reads(&mut rig, &stems, 10);
    rig.deck.set_speed(1.0);
    rig.deck.seek(40_100);
    hash.reads(&mut rig, &stems, 30);
    rig.deck.set_speed(-0.8);
    rig.deck.set_loop(None);
    hash.reads(&mut rig, &stems, 10);

    assert_eq!(hash.0, EXPECTED_MIXED, "actual hash {:#018X}", hash.0);
}

#[test]
fn a_loop_shorter_than_a_buffer_produces_the_pinned_output() {
    let stems = stems();
    let mut rig = Rig::new();
    rig.deck.load(stems.samples() as u64);
    let mut hash = Fnv::new();

    rig.set_loop(&stems, 20_000, 20_080); // 40 frames, shorter than the fade
    rig.deck.seek(20_000);
    hash.reads(&mut rig, &stems, 25);
    rig.deck.seek(20_000); // a seek while a wrap crossfade runs
    hash.reads(&mut rig, &stems, 25);

    assert_eq!(hash.0, EXPECTED_SHORT_LOOP, "actual hash {:#018X}", hash.0);
}
