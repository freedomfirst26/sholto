//! No read path allocates: copy, stem sum, sinc, key lock, loop wrap, tail capture and handover.

mod source_support;

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use sholto_dsp::source::{Audio, LoopBounds};
use source_support::*;

#[test]
fn a_deck_allocates_nothing() {
    let track = sine(4 * RATE, 1_000.0);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    let mut out = vec![0.0; 513 * 2];
    let Rig { deck, kernel } = &mut rig;
    no_alloc::run(|| {
        for (speed, key_lock) in [(1.0, false), (1.37, false), (-8.0, false), (1.08, true)] {
            deck.set_speed(speed);
            deck.set_key_lock(key_lock);
            deck.seek(48_000);
            deck.read(kernel, Audio::Track(&track), &mut out);
            deck.read(kernel, Audio::Track(&track), &mut out);
        }
        deck.switch_to_stems(track.len() as u64);
        deck.set_stem_gain(2, 0.5);
        deck.build_loop_tail(stems.slices(), 49_000);
        deck.set_loop(Some(LoopBounds {
            start: 48_000,
            end: 49_000,
        }));
        for (speed, key_lock) in [(1.05, true), (1.0, false), (1.37, false)] {
            deck.set_speed(speed);
            deck.set_key_lock(key_lock);
            for _ in 0..10 {
                deck.read(kernel, Audio::Stems(stems.slices()), &mut out);
            }
        }
    });
}
