//! What each exported order does on the caller's thread before it is queued: the effects' control halves
//! (`Effects/DeckEffectFactory.cs`, the setters of each effect and `Decks/DeckMixer.cs`'s tempo rules).

pub mod effects;

pub use effects::EffectControls;

use sholto_dsp::fx::{EffectKind, MIX_PARAM_ID};

use crate::abi::sh_engine_config;
use crate::queue::{Batch, OrderKind};

/// The caller's-thread half: what knobs and tempo mean. It lives under the host's lock and may allocate.
pub struct ControlState {
    decks: Vec<EffectControls>,
}

impl ControlState {
    pub fn new(config: &sh_engine_config) -> Self {
        Self {
            decks: (0..config.deck_count)
                .map(|_| EffectControls::new(config))
                .collect(),
        }
    }

    /// Turns one asked-for order into what is queued. Only an order for which [`OrderKind::may_expand`] is true may
    /// become more than one (up to `MAX_BATCH`); any other becomes at most one. Orders carrying buffers do not pass
    /// through here.
    pub fn translate(&mut self, asked: OrderKind, batch: &mut Batch) {
        let decks = &mut self.decks;
        match asked {
            OrderKind::EffectParam {
                deck,
                effect,
                param,
                value,
            } => {
                if param == MIX_PARAM_ID {
                    batch.push(OrderKind::EffectMix {
                        deck,
                        effect,
                        mix: value,
                    });
                } else if let Some(controls) = decks.get_mut(deck as usize)
                    && let Some(settings) = controls.param(effect, param, value)
                {
                    batch.push(OrderKind::EffectSettings { deck, settings });
                }
            }
            OrderKind::EffectTempo { deck, bpm } => {
                if let Some(controls) = decks.get_mut(deck as usize) {
                    for settings in controls.tempo(bpm).into_iter().flatten() {
                        batch.push(OrderKind::EffectSettings { deck, settings });
                    }
                }
            }
            OrderKind::Grid {
                deck,
                anchor_sec,
                beat_period_sec,
            } => {
                if let Some(controls) = decks.get_mut(deck as usize) {
                    let settings = controls.grid(anchor_sec, beat_period_sec);
                    batch.push(OrderKind::EffectSettings { deck, settings });
                }
            }
            OrderKind::EffectReset { deck, effect } => {
                if let Some(controls) = decks.get_mut(deck as usize) {
                    let wanted = EffectKind::CHAIN
                        .into_iter()
                        .filter(|&kind| effect.is_none_or(|one| one == kind));
                    for kind in wanted {
                        // The target is cleared now, so that an enable sent afterwards survives the fade.
                        if let Some(settings) = controls.reset(kind) {
                            batch.push(OrderKind::EffectSettings { deck, settings });
                        }
                        batch.push(OrderKind::EffectClear { deck, effect: kind });
                    }
                }
            }
            other => {
                batch.push(other);
            }
        }
    }
}
