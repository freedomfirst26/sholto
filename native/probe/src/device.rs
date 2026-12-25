//! A safe owner of the C shim in `csrc/shim.c`.

use std::ffi::{c_char, c_int, c_void, CStr};
use std::ptr::NonNull;

use crate::recorder::Recorder;

pub const SAMPLE_RATE: u32 = 48_000;
pub const PERIODS: u32 = 3;

#[repr(C)]
struct RawProbe {
    _opaque: [u8; 0],
}

type FillFn = unsafe extern "C" fn(*mut c_void, *mut f32, u32, u32);

extern "C" {
    fn probe_new() -> *mut RawProbe;
    fn probe_free(probe: *mut RawProbe);
    fn probe_error_text(result: c_int) -> *const c_char;
    fn probe_context_init(probe: *mut RawProbe) -> c_int;
    fn probe_playback_count(probe: *const RawProbe) -> u32;
    fn probe_playback_name(probe: *const RawProbe, index: u32) -> *const c_char;
    fn probe_open(
        probe: *mut RawProbe,
        index: i32,
        channels: u32,
        sample_rate: u32,
        period_ms: u32,
        periods: u32,
        fill: FillFn,
        user: *mut c_void,
    ) -> c_int;
    fn probe_start(probe: *mut RawProbe) -> c_int;
    fn probe_backend_name(probe: *const RawProbe) -> *const c_char;
    fn probe_device_name(probe: *const RawProbe) -> *const c_char;
    fn probe_internal_rate(probe: *const RawProbe) -> u32;
    fn probe_internal_channels(probe: *const RawProbe) -> u32;
    fn probe_internal_period_frames(probe: *const RawProbe) -> u32;
    fn probe_internal_periods(probe: *const RawProbe) -> u32;
    fn probe_thread_id() -> i32;
    fn probe_set_rttime_limit(microseconds: u64) -> c_int;
    fn probe_thread_policy(thread_id: i32, priority: *mut i32) -> c_int;
}

/// The sound thread: stamp the time, then write silence.
unsafe extern "C" fn fill(user: *mut c_void, output: *mut f32, frames: u32, channels: u32) {
    // SAFETY: `user` is the Recorder given to `Device::start`, which outlives the device.
    let recorder = unsafe { &*(user as *const Recorder) };
    recorder.on_callback(recorder.now_ns());
    if recorder.needs_thread_id() {
        // SAFETY: takes no arguments and only asks the kernel for the caller's id.
        recorder.publish_thread_id(unsafe { probe_thread_id() });
    }
    // SAFETY: miniaudio hands a buffer of `frames * channels` f32 samples; all-zero bytes are 0.0.
    unsafe { std::ptr::write_bytes(output, 0, frames as usize * channels as usize) };
}

/// What the server actually gave, which need not be what was asked.
pub struct Opened {
    pub backend: String,
    pub name: String,
    pub rate: u32,
    pub channels: u32,
    pub period_frames: u32,
    pub periods: u32,
}

/// An audio context and, after `start`, a running playback device. Dropping it stops the sound thread; the
/// lifetime keeps the recorder alive until then.
pub struct Device<'r> {
    raw: NonNull<RawProbe>,
    _recorder: std::marker::PhantomData<&'r Recorder>,
}

fn text(pointer: *const c_char) -> String {
    if pointer.is_null() {
        return String::new();
    }
    // SAFETY: the shim returns NUL-terminated strings that live at least as long as this call.
    unsafe { CStr::from_ptr(pointer) }
        .to_string_lossy()
        .into_owned()
}

fn check(what: &str, result: c_int) -> Result<(), String> {
    if result == 0 {
        return Ok(());
    }
    // SAFETY: any integer is accepted; the result is a static string.
    let why = text(unsafe { probe_error_text(result) });
    Err(format!("{what}: {why} (miniaudio result {result})"))
}

impl<'r> Device<'r> {
    pub fn new() -> Result<Self, String> {
        // SAFETY: no arguments; a null result is checked.
        let raw = NonNull::new(unsafe { probe_new() }).ok_or("out of memory")?;
        let device = Self {
            raw,
            _recorder: std::marker::PhantomData,
        };
        // SAFETY: `raw` is live until drop.
        check("no sound system could be opened", unsafe {
            probe_context_init(device.raw.as_ptr())
        })?;
        Ok(device)
    }

    pub fn playback_names(&self) -> Vec<String> {
        // SAFETY: `raw` is live; indices are below the count.
        unsafe {
            (0..probe_playback_count(self.raw.as_ptr()))
                .map(|i| text(probe_playback_name(self.raw.as_ptr(), i)))
                .collect()
        }
    }

    /// Opens and starts the device; `index` is into `playback_names`, `None` is the default device. Call once.
    pub fn start(
        &mut self,
        index: Option<usize>,
        channels: u32,
        period_ms: u32,
        recorder: &'r Recorder,
    ) -> Result<Opened, String> {
        let index = match index {
            Some(i) => i32::try_from(i).map_err(|_| "device index out of range")?,
            None => -1,
        };
        let raw = self.raw.as_ptr();
        // SAFETY: `raw` is live; `recorder` outlives `self` (lifetime 'r) and is only read through atomics.
        unsafe {
            check(
                "the device could not be opened",
                probe_open(
                    raw,
                    index,
                    channels,
                    SAMPLE_RATE,
                    period_ms,
                    PERIODS,
                    fill,
                    recorder as *const Recorder as *mut c_void,
                ),
            )?;
            check("the device could not be started", probe_start(raw))?;
            Ok(Opened {
                backend: text(probe_backend_name(raw)),
                name: text(probe_device_name(raw)),
                rate: probe_internal_rate(raw),
                channels: probe_internal_channels(raw),
                period_frames: probe_internal_period_frames(raw),
                periods: probe_internal_periods(raw),
            })
        }
    }
}

impl Drop for Device<'_> {
    fn drop(&mut self) {
        // SAFETY: `raw` came from `probe_new` and is freed once, here.
        unsafe { probe_free(self.raw.as_ptr()) };
    }
}

pub fn set_rttime_limit(microseconds: u64) -> bool {
    // SAFETY: passes a plain number to setrlimit.
    unsafe { probe_set_rttime_limit(microseconds) == 0 }
}

/// The kernel's view of a thread's scheduling, as text.
pub fn scheduling_of(thread_id: i32) -> String {
    let mut priority = 0;
    // SAFETY: `priority` is a valid place for one i32.
    match unsafe { probe_thread_policy(thread_id, &mut priority) } {
        0 => "normal".to_string(),
        1 => format!("SCHED_FIFO {priority}"),
        2 => format!("SCHED_RR {priority}"),
        -1 => "unknown".to_string(),
        other => format!("policy {other}"),
    }
}
