//! The sound thread's work for one buffer: `CueOutputRouter.Render` around the decks, after the waiting orders.

use sholto_dsp::bus::meter::max_abs;
use sholto_dsp::bus::mix::{bus_gains, mix_deck_into};

use crate::abi::now_ticks;
use crate::engine::Engine;
use crate::sound::SoundIo;

/// Applies the orders waiting, renders `out`, publishes the decks and timing and feeds the tap. Returns the number of
/// the last bus or tap order applied. It does not allocate, lock, block or panic.
pub fn render(engine: &mut Engine, io: &mut SoundIo, out: &mut [f32], channels: usize) -> u64 {
    let started = now_ticks();
    let frames = out.len().checked_div(channels).unwrap_or(0);
    if let Some(timing) = &mut engine.timing {
        timing.arrived(io.state.shared().gaps(), started, frames);
    }

    // Read the count once, so that a host sending without pause cannot keep the sound thread here.
    for _ in 0..io.orders.available() {
        let Some(order) = io.orders.pop() else { break };
        let (deck, seq) = (order.kind.deck().unwrap_or(0), order.seq);
        if !engine.apply(order, &mut io.events, &mut io.tap) {
            io.state.count_dropped_order();
            io.events.order_dropped(deck, seq);
        }
    }

    out.fill(0.0);
    if channels > 0 {
        // One piece for any buffer a device gives; only beyond that is it cut.
        let piece = engine.block_frames.saturating_mul(channels);
        for block in out.chunks_mut(piece.max(1)) {
            render_block(engine, io, block, channels);
        }
    }

    for (index, deck) in engine.decks.iter().enumerate() {
        io.state
            .publish_deck(index, &deck.snapshot(), deck.applied_seq);
    }

    if let Some(timing) = &mut engine.timing {
        let shared = io.state.shared();
        timing.finished(shared.durations(), started, now_ticks(), frames);
        let (over, late) = (shared.durations().misses(), shared.gaps().misses());
        io.state
            .publish_timing(over, late, timing.deadline_micros());
    }
    engine.bus_applied
}

/// Both buses of one zeroed block.
fn render_block(engine: &mut Engine, io: &mut SoundIo, out: &mut [f32], channels: usize) {
    let frames = out.len() / channels;
    let headroom = engine.headroom;
    // Read once per buffer.
    let (master_cue, knob) = (engine.master_cue, engine.knob);
    for (index, deck) in engine.decks.iter_mut().enumerate() {
        let (master_gain, cue) = (deck.master_gain, deck.cue);
        // Every deck is pulled, muted or not.
        let stereo = deck.render(frames, &engine.kernel, &mut io.events);
        let gains = bus_gains(cue, master_gain, master_cue, knob);
        // The meter reads what this deck puts on the master bus, headroom included, before the limiter.
        if gains.master > 0.0 {
            io.state
                .raise_peak(index, max_abs(stereo) * gains.master * headroom);
        }
        if gains.master == 0.0 && gains.cue == 0.0 {
            continue;
        }
        let mut scaled = gains;
        scaled.master *= headroom;
        scaled.cue *= headroom;
        mix_deck_into(out, stereo, frames, channels, scaled);
    }

    engine.master_limiter.process(out, channels, 0);
    if channels >= 4 {
        engine.cue_limiter.process(out, channels, 2);
    }
    // The finished buffer goes to the tap once; it copies channels 1 and 2.
    io.tap.write(out, channels);
}
