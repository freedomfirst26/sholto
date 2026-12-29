//! Where the engine plugs into the C interface: what `abi.rs` and `sound.rs` call.

use crate::abi::sh_engine_config;
use crate::engine::Engine;
use crate::render;
use crate::sound::SoundIo;

pub use crate::control::ControlState;

/// The sound thread's half: the decks and buses.
pub struct EngineCore {
    engine: Engine,
}

impl EngineCore {
    /// All the engine's memory is allocated here. The config has already passed `abi.rs`'s range checks; the rest of
    /// it is checked here.
    pub fn new(config: &sh_engine_config) -> Result<Self, String> {
        Ok(Self {
            engine: Engine::new(config)?,
        })
    }

    /// One buffer: apply the waiting orders, render, publish the decks (and peaks, timing), and feed `io.tap` with the
    /// finished buffer. It does not allocate, lock, block or panic. Returns the number of the last bus or tap order
    /// applied so far; the caller (`SoundSide::render`) publishes it after the tap counts, and also does the stamp, the
    /// callback count and the fault handling.
    pub fn render(&mut self, io: &mut SoundIo, out: &mut [f32], channels: usize) -> u64 {
        render::render(&mut self.engine, io, out, channels)
    }

    /// Forgets when the last buffer arrived: the next one records no gap. No allocation.
    pub fn restart_timing(&mut self) {
        self.engine.restart_timing();
    }
}
