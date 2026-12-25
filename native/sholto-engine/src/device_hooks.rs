//! Where the sound card plugs into the C interface; `src/device` does the work. The signatures are what `abi.rs` calls.
//! Everything here runs on a host thread, one call at a time.

use crate::abi::{sh_device_config, sh_device_info};
use crate::device::{Backend, Card, Running};
use crate::sound::SoundSide;

pub use crate::device::DeviceError;

/// Must stay `Send`. Dropping it stops a running device.
#[derive(Default)]
pub struct DeviceHooks {
    backend: Backend,
    running: Option<Running>,
}

impl DeviceHooks {
    pub fn new() -> Self {
        Self::default()
    }

    /// For tests: miniaudio's silent device in place of the sound system.
    #[doc(hidden)]
    pub fn with_null_backend() -> Self {
        Self {
            backend: Backend::Null,
            running: None,
        }
    }

    /// For tests: the float control register of the running device's callback.
    #[doc(hidden)]
    pub fn callback_float_control(&self) -> Option<u32> {
        self.running.as_ref().map(Running::float_control)
    }

    /// The output devices, by the names miniaudio gives them.
    pub fn list(&mut self) -> Result<Vec<sh_device_info>, DeviceError> {
        Ok(Card::new(self.backend)?.devices())
    }

    /// Takes the sound side and renders it from the device's thread. On failure it gives the sound side back. The
    /// caller does not call this while a device runs (it has no second sound side to give).
    pub fn start(
        &mut self,
        config: &sh_device_config,
        sound: Box<SoundSide>,
    ) -> Result<(), (Box<SoundSide>, DeviceError)> {
        self.running = Some(Running::start(self.backend, config, sound)?);
        Ok(())
    }

    /// Stops the device, waits for its thread to leave the callback, and returns the sound side; `None` when nothing
    /// was running. `sh_engine_destroy` relies on the wait.
    pub fn stop(&mut self) -> Option<Box<SoundSide>> {
        self.running.take().and_then(Running::stop)
    }
}
