//! Where the sound card plugs into the C interface. **The device work (src/device) takes this file over** and replaces
//! the bodies; the signatures are what `abi.rs` calls. Everything here runs on a host thread, one call at a time.

use crate::abi::{SH_ERR_DEVICE, sh_device_config, sh_device_info};
use crate::sound::SoundSide;

/// A status code and its text.
pub type DeviceError = (i32, String);

const NOT_BUILT: &str = "this build has no sound card support";

/// Must stay `Send`.
#[derive(Default)]
pub struct DeviceHooks {}

impl DeviceHooks {
    pub fn new() -> Self {
        Self {}
    }

    /// The output devices, by the names miniaudio gives them.
    pub fn list(&mut self) -> Result<Vec<sh_device_info>, DeviceError> {
        Err((SH_ERR_DEVICE, NOT_BUILT.into()))
    }

    /// Takes the sound side and renders it from the device's thread. On failure it gives the sound side back.
    pub fn start(
        &mut self,
        _config: &sh_device_config,
        sound: Box<SoundSide>,
    ) -> Result<(), (Box<SoundSide>, DeviceError)> {
        Err((sound, (SH_ERR_DEVICE, NOT_BUILT.into())))
    }

    /// Stops the device, waits for its thread to leave the callback, and returns the sound side; `None` when nothing
    /// was running. `sh_engine_destroy` relies on the wait.
    pub fn stop(&mut self) -> Option<Box<SoundSide>> {
        None
    }
}
