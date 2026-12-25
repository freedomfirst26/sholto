//! `devices`: the output devices by the names the engine gives them.

use std::ffi::CStr;

use sholto_engine::abi::{SH_OK, sh_device_info, sh_devices_list, sh_last_error};

use crate::engine::Engine;

/// More than any machine lists.
const CAPACITY: usize = 64;

pub fn list() -> Result<(), String> {
    let engine = Engine::new(1, 4096)?;
    let blank = sh_device_info {
        name: [0; 256],
        max_channels: 0,
        is_default: 0,
    };
    let mut devices = vec![blank; CAPACITY];
    let mut total = 0;
    // SAFETY: a live handle, room for `CAPACITY`, and a live local.
    let code = unsafe {
        sh_devices_list(
            engine.handle(),
            devices.as_mut_ptr(),
            CAPACITY as u32,
            &mut total,
        )
    };
    if code != SH_OK {
        // SAFETY: nul-terminated, and copied before this thread calls the library again.
        let text = unsafe { CStr::from_ptr(sh_last_error()) };
        return Err(text.to_string_lossy().into_owned());
    }
    for device in devices.iter().take(total as usize) {
        let name = CStr::from_bytes_until_nul(&device.name)
            .map(CStr::to_string_lossy)
            .unwrap_or_default();
        let default = if device.is_default != 0 {
            " (default)"
        } else {
            ""
        };
        println!("{name}: {} channels{default}", device.max_channels);
    }
    Ok(())
}
