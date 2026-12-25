//! `sh_render` allocates nothing, whatever the orders and the decks do.

mod engine_support;
#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use engine_support::*;
use sholto_engine::abi::*;

#[test]
fn rendering_never_allocates() {
    let mut engine = Engine::with(sh_engine_config {
        deck_count: 4,
        ..Default::default()
    });
    let track = saw(48_000, 0.4);
    let stem = saw(48_000, 0.2);
    let mut out = vec![0.0_f32; 4800 * 4];
    let run = |engine: &Engine, out: &mut [f32]| {
        no_alloc::run(|| engine.render_into(&mut out[..512 * 4], 4));
        no_alloc::run(|| engine.render_into(out, 4));
    };

    run(&engine, &mut out);
    for deck in 0..4 {
        engine.load(deck, track);
        engine.play(deck, true);
    }
    // SAFETY: a live handle, in each call below.
    engine.order(|e| unsafe { sh_tap_arm(e, 1, NULL) });
    for effect in 0..SH_EFFECT_COUNT {
        engine.effect(0, effect, 0, 1.0);
        engine.effect(0, effect, 100, 0.5);
    }
    // SAFETY: as above.
    engine.order(|e| unsafe { sh_deck_set_effect_tempo(e, 0, 174.0, NULL) });
    engine.speed(1, -1.5);
    engine.speed(2, 1.3);
    engine.key_lock(2, true);
    run(&engine, &mut out);

    engine.stems(3, [stem; 4], false);
    run(&engine, &mut out);
    // SAFETY: as above.
    engine.order(|e| unsafe { sh_deck_set_loop(e, 3, 1, 0, 4096, NULL) });
    engine.speed(3, 0.8);
    run(&engine, &mut out);

    // SAFETY: as above.
    engine.order(|e| unsafe { sh_deck_reset_effect(e, 0, SH_ALL_EFFECTS, NULL) });
    engine.seek(0, 95_000);
    run(&engine, &mut out);
    run(&engine, &mut out);
    engine.load(1, track);
    // SAFETY: as above.
    engine.order(|e| unsafe { sh_deck_unload(e, 3, NULL) });
    run(&engine, &mut out);
    assert!(!engine.events().is_empty());
}
