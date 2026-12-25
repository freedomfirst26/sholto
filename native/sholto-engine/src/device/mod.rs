//! The sound card, through the vendored miniaudio. `shim.c` keeps miniaudio's structs on the C side.
//!
//! Threads: [`Running::start`] and [`Running::stop`] are called by the host (any thread but the sound one). Between
//! them the device's thread owns the sound side; stop joins that thread before handing the sound side back.

mod card;
mod direct;
mod ffi;
mod running;
mod thread;

pub use card::Card;
pub use direct::DirectCallback;
pub use running::Running;
/// Public for the timing tests, which have to run as the sound thread does.
#[doc(hidden)]
pub use thread::DenormalsOff;
pub(crate) use thread::sleep_until;

/// The C# engine's `EngineAudio.SampleRate`, and the only rate a device is opened at: `sh_device_config` carries none.
pub const SAMPLE_RATE: u32 = 48_000;

/// A status code and its text.
pub type DeviceError = (i32, String);

/// Which sound systems to try.
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub enum Backend {
    /// PulseAudio (which PipeWire serves), then ALSA, then JACK.
    #[default]
    System,
    /// miniaudio's silent device, for tests.
    Null,
}
