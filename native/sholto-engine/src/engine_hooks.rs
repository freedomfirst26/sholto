//! Where the engine plugs into the C interface. **The engine assembly (deck, chain, engine, render, control) takes this
//! file over** and replaces the bodies; the signatures are what `abi.rs` and `sound.rs` call.
//!
//! Until then: orders are taken off the queue and counted as applied, buffers are handed straight back, and the output
//! is silence.

use crate::abi::sh_engine_config;
use crate::queue::{Batch, OrderKind};
use crate::sound::SoundIo;
use crate::state::DeckSnapshot;

/// The sound thread's half: the decks and buses.
pub struct EngineCore {
    applied: [u64; crate::abi::SH_MAX_DECKS as usize],
    bus_applied: u64,
}

impl EngineCore {
    /// All the engine's memory is allocated here. The config has already passed `abi.rs`'s range checks.
    pub fn new(_config: &sh_engine_config) -> Result<Self, String> {
        Ok(Self {
            applied: [0; crate::abi::SH_MAX_DECKS as usize],
            bus_applied: 0,
        })
    }

    /// One buffer: apply the waiting orders, render, publish. It must not allocate, lock, block or panic. The caller
    /// (`SoundSide::render`) does the stamp, the callback count, the tap counts and the fault handling.
    pub fn render(&mut self, io: &mut SoundIo, out: &mut [f32], _channels: usize) {
        if io.state.shared().take_test_panic() {
            #[allow(clippy::panic)]
            {
                panic!("test panic in the sound path");
            }
        }
        for _ in 0..io.orders.available() {
            let Some(order) = io.orders.pop() else { break };
            let deck = order.kind.deck();
            match deck.and_then(|d| self.applied.get_mut(d as usize)) {
                Some(applied) => *applied = order.seq,
                None => self.bus_applied = order.seq,
            }
            match order.kind {
                OrderKind::LoadTrack { deck, track } => io.events.release(deck, track),
                OrderKind::SwitchToStems { deck, stems, .. } => {
                    for stem in stems {
                        io.events.release(deck, stem);
                    }
                }
                OrderKind::TapArm { on } => io.tap.set_armed(on),
                _ => {}
            }
        }
        out.fill(0.0);
        for (deck, applied) in self.applied.iter().enumerate() {
            io.state
                .publish_deck(deck, &DeckSnapshot::default(), *applied);
        }
        io.state.publish_bus(self.bus_applied);
    }
}

/// The caller's-thread half: what knobs and tempo mean. It lives under the host's lock and may allocate.
pub struct ControlState {}

impl ControlState {
    pub fn new(_config: &sh_engine_config) -> Self {
        Self {}
    }

    /// Turns one asked-for order into what is queued. Only an order for which [`OrderKind::may_expand`] is true may
    /// become more than one (up to `MAX_BATCH`); any other becomes at most one. Orders carrying buffers do not pass
    /// through here.
    pub fn translate(&mut self, asked: OrderKind, batch: &mut Batch) {
        batch.push(asked);
    }
}
