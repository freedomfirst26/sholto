//! One miniaudio context with its list of playback devices and, once opened, the device.

use std::ffi::{CStr, c_int, c_void};
use std::ptr::NonNull;

use crate::abi::{SH_ERR_DEVICE, sh_device_config, sh_device_info};
use crate::device::ffi::{self, FillFn, GoneFn, RawCard};
use crate::device::{Backend, DeviceError};

/// The C# engine's `EngineAudio.SampleRate`. `sh_device_config` carries no rate.
const SAMPLE_RATE: u32 = 48_000;

/// Dropping it stops the device and joins its thread.
pub struct Card {
    raw: NonNull<RawCard>,
}

// SAFETY: miniaudio's context and device are not tied to the thread that made them, and `Card` is not `Sync`, so only
// one thread at a time calls into it.
unsafe impl Send for Card {}

fn error(what: &str, result: c_int) -> DeviceError {
    // SAFETY: any number is accepted; the answer is a static nul-terminated string.
    let why = unsafe { CStr::from_ptr(ffi::shd_error_text(result)) };
    let why = why.to_string_lossy();
    (
        SH_ERR_DEVICE,
        format!("{what}: {why} (miniaudio result {result})"),
    )
}

impl Card {
    /// Connects to the sound system and lists its playback devices.
    pub fn new(backend: Backend) -> Result<Self, DeviceError> {
        // SAFETY: no arguments; a null answer is checked.
        let raw = NonNull::new(unsafe { ffi::shd_new() })
            .ok_or_else(|| (SH_ERR_DEVICE, "out of memory".to_string()))?;
        let card = Self { raw };
        let null_backend = c_int::from(backend == Backend::Null);
        // SAFETY: `raw` is live until drop.
        match unsafe { ffi::shd_context_init(card.raw.as_ptr(), null_backend) } {
            0 => Ok(card),
            result => Err(error("no sound system could be opened", result)),
        }
    }

    fn count(&self) -> u32 {
        // SAFETY: `raw` is live.
        unsafe { ffi::shd_count(self.raw.as_ptr()) }
    }

    fn name(&self, index: u32) -> &[u8] {
        // SAFETY: `raw` is live; the string is in the context's list, which does not change after `new`.
        unsafe { CStr::from_ptr(ffi::shd_name(self.raw.as_ptr(), index)) }.to_bytes()
    }

    fn is_default(&self, index: u32) -> bool {
        // SAFETY: `raw` is live.
        unsafe { ffi::shd_is_default(self.raw.as_ptr(), index) != 0 }
    }

    pub fn devices(&mut self) -> Vec<sh_device_info> {
        (0..self.count())
            .map(|index| {
                let mut name = [0; 256];
                // The last byte stays 0.
                for (to, from) in name.iter_mut().take(255).zip(self.name(index)) {
                    *to = *from;
                }
                sh_device_info {
                    name,
                    // SAFETY: `raw` is live, and `&mut self` keeps this the only call into the context.
                    max_channels: unsafe { ffi::shd_max_channels(self.raw.as_ptr(), index) },
                    is_default: u32::from(self.is_default(index)),
                }
            })
            .collect()
    }

    /// The device with this name; for an empty name, the default one.
    pub fn find(&self, name: &[u8]) -> Result<u32, DeviceError> {
        let name = name.split(|&byte| byte == 0).next().unwrap_or_default();
        let found = (0..self.count()).find(|&index| {
            if name.is_empty() {
                self.is_default(index)
            } else {
                self.name(index) == name
            }
        });
        found.ok_or_else(|| {
            let text = if name.is_empty() {
                "no default playback device".to_string()
            } else {
                format!("no playback device '{}'", String::from_utf8_lossy(name))
            };
            (SH_ERR_DEVICE, text)
        })
    }

    /// Opens device `index` and starts it. Call once. The period and count have the C# engine's lower limits.
    ///
    /// # Safety
    ///
    /// `fill` and `gone` must be sound to call with `user`, from any thread, until this `Card` is dropped.
    pub unsafe fn start(
        &mut self,
        index: u32,
        config: &sh_device_config,
        fill: FillFn,
        gone: GoneFn,
        user: *mut c_void,
    ) -> Result<(), DeviceError> {
        // SAFETY: `raw` is live; the caller's promise about the callbacks.
        let result = unsafe {
            ffi::shd_open(
                self.raw.as_ptr(),
                index,
                config.channels,
                SAMPLE_RATE,
                config.period_ms.max(1),
                config.periods.max(2),
                fill,
                gone,
                user,
            )
        };
        match result {
            0 => Ok(()),
            result => Err(error("the sound card could not be started", result)),
        }
    }
}

impl Drop for Card {
    fn drop(&mut self) {
        // SAFETY: `raw` came from `shd_new` and is freed once, here.
        unsafe { ffi::shd_free(self.raw.as_ptr()) };
    }
}
