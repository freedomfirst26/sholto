//! The sound side as one owned value. Whoever holds it (the device callback, or `sh_render` while no device runs) is
//! the sound thread; holding it by `&mut` is what keeps there being only one.

use std::panic::{AssertUnwindSafe, catch_unwind};
use std::sync::Arc;

use crate::abi::{SH_ERR_FAULTED, SH_ERR_PANIC, SH_OK, now_ticks};
use crate::engine_hooks::EngineCore;
use crate::events::{EventSender, TapWriter};
use crate::fault::panic_text;
use crate::queue::OrderReader;
use crate::state::{Shared, StatePublisher};

/// The sound thread's ends of everything that joins it to the host.
pub struct SoundIo {
    pub orders: OrderReader,
    pub events: EventSender,
    pub tap: TapWriter,
    pub state: StatePublisher,
}

pub struct SoundSide {
    core: EngineCore,
    io: SoundIo,
}

impl SoundSide {
    pub fn new(core: EngineCore, io: SoundIo) -> Self {
        Self { core, io }
    }

    /// Fills the interleaved buffer and returns `SH_OK`. This is the net under the whole sound path: a panic gives
    /// silence and `SH_ERR_PANIC`, raises the fault flag, and every later call gives silence and `SH_ERR_FAULTED`
    /// without running the engine again. It takes no lock and, unless it panics, does not allocate.
    pub fn render(&mut self, out: &mut [f32], channels: usize) -> i32 {
        if self.io.state.shared().faulted() {
            out.fill(0.0);
            return SH_ERR_FAULTED;
        }
        self.io.state.stamp_begin();
        let Self { core, io } = self;
        // Unwind safety: after a panic neither is used to make sound again.
        let result = catch_unwind(AssertUnwindSafe(|| {
            if io.state.shared().take_test_panic() {
                #[allow(clippy::panic)]
                {
                    panic!("test panic in the sound path");
                }
            }
            core.render(io, out, channels)
        }));
        let (captured, dropped) = (io.tap.captured_frames(), io.tap.dropped_frames());
        io.state.publish_tap(captured, dropped);
        let code = match result {
            Ok(bus_applied) => {
                // After the tap counts: a host that sees an arm order applied sees its counts too.
                io.state.publish_bus(bus_applied);
                SH_OK
            }
            Err(payload) => {
                out.fill(0.0);
                io.state.fault(panic_text(payload.as_ref()));
                SH_ERR_PANIC
            }
        };
        io.state.count_callback();
        io.state.stamp_end(now_ticks());
        code
    }

    /// Take it before handing the sound side to the device, to report a lost device from another thread.
    pub fn shared_handle(&self) -> Arc<Shared> {
        self.io.state.shared_handle()
    }

    /// The device callback publishes its Linux thread id here on its first call.
    pub fn set_audio_thread_id(&mut self, id: u64) {
        self.io.state.set_audio_thread_id(id);
        // A device is starting: the time it was stopped is not a gap between callbacks.
        self.core.restart_timing();
    }
}
