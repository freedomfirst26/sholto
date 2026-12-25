//! The C interface: every exported function and every struct that crosses it. csbindgen reads this file to write
//! `src/Sholto.App.Audio.Native/NativeMethods.g.cs`; `docs/plans/rust-engine/frozen/abi.md` is the contract in words.
//! Any change to a struct or signature here raises [`SH_ABI_VERSION`].
//!
//! Rules for every function: it may be called from any thread but the sound thread; it wraps its body in
//! `catch_unwind`; a status is `SH_OK` or a negative `SH_ERR_*` whose text `sh_last_error` gives; no argument is a
//! function pointer, so the library never calls the host.
#![allow(non_camel_case_types)]

use std::ffi::c_char;
use std::mem::size_of;
use std::sync::{Arc, Mutex, MutexGuard, PoisonError, TryLockError};

use sholto_dsp::bus::mix::HeadphoneMix;
use sholto_dsp::fx::EffectKind;
use sholto_dsp::source::{LoopBounds, STEM_COUNT};

use crate::device_hooks::DeviceHooks;
use crate::engine_hooks::{ControlState, EngineCore};
use crate::events::{EventReader, TapReader, event_channel, tap_channel};
use crate::fault::{fail, guard, guard_or, last_error_ptr};
use crate::queue::{self, Batch, MAX_BATCH, ORDER_CAPACITY, OrderKind, OrderWriter};
use crate::sound::{SoundIo, SoundSide};
use crate::state::Shared;
use crate::test_loop::TestLoop;

// ---- version and limits ----

pub const SH_ABI_VERSION: u32 = 1;

pub const SH_MAX_DECKS: u32 = 8;
pub const SH_EFFECT_COUNT: u32 = 10;
/// `sh_deck_reset_effect`: every effect.
pub const SH_ALL_EFFECTS: u32 = 0xFFFF_FFFF;
/// Buffers the library may hold at once, counting those whose release has not been polled.
pub const SH_MAX_BORROWED_BUFFERS: u32 = 256;
/// Entries `sh_abi_sizes` writes.
pub const SH_STRUCT_COUNT: u32 = 9;

// ---- errors ----

pub const SH_OK: i32 = 0;
pub const SH_ERR_ARG: i32 = -1;
pub const SH_ERR_STATE: i32 = -2;
pub const SH_ERR_QUEUE_FULL: i32 = -3;
pub const SH_ERR_DEVICE: i32 = -4;
pub const SH_ERR_FAULTED: i32 = -5;
pub const SH_ERR_VERSION: i32 = -6;
pub const SH_ERR_PANIC: i32 = -7;

// ---- events ----

pub const SH_EV_END_OF_TRACK: u32 = 1;
pub const SH_EV_BUFFER_RELEASED: u32 = 2;
pub const SH_EV_FAULT: u32 = 3;
pub const SH_EV_ORDER_DROPPED: u32 = 4;
pub const SH_EV_DEVICE_LOST: u32 = 5;

// ---- structs ----

/// Tunables read once, by `sh_engine_create`.
#[repr(C)]
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct sh_options {
    pub varispeed_max_speed: f64,
    pub varispeed_sinc_cutoff: f64,
    pub varispeed_sinc_kaiser_beta: f64,
    pub key_lock_min_speed: f64,
    pub key_lock_max_speed: f64,
    pub loop_fade_ms: f64,
    pub trim_max_db: f64,
    pub drive_reference: f64,
    pub reverb_min_seconds: f64,
    pub reverb_max_seconds: f64,
    pub reverb_damping: f64,
    pub reverb_wet_gain: f64,
    pub reverb_input_gain: f64,
    pub flanger_min_delay_ms: f64,
    pub flanger_max_delay_ms: f64,
    pub flanger_feedback: f64,
    pub filter_resonance: f64,
    pub filter_min_hz: f64,
    pub filter_max_hz: f64,
    pub timing_bucket_width_ms: f64,
    pub timing_late_multiple: f64,
    pub varispeed_sinc_taps: u32,
    pub varispeed_sinc_phases: u32,
    pub key_lock_window_frames: u32,
    pub key_lock_search_frames: u32,
    pub key_lock_correlation_decimation: u32,
    pub timing_callback_bucket_count: u32,
    pub timing_gap_bucket_count: u32,
    pub timing_enabled: u32,
}

/// The defaults are the C# options' defaults.
impl Default for sh_options {
    fn default() -> Self {
        Self {
            varispeed_max_speed: 8.0,
            varispeed_sinc_cutoff: 0.9,
            varispeed_sinc_kaiser_beta: 9.0,
            key_lock_min_speed: 0.5,
            key_lock_max_speed: 2.0,
            loop_fade_ms: 256.0 / 48.0,
            trim_max_db: 12.0,
            drive_reference: std::f64::consts::FRAC_1_SQRT_2,
            reverb_min_seconds: 0.3,
            reverb_max_seconds: 12.0,
            reverb_damping: 0.4,
            reverb_wet_gain: 0.35,
            reverb_input_gain: 0.1,
            flanger_min_delay_ms: 0.3,
            flanger_max_delay_ms: 4.0,
            flanger_feedback: 0.5,
            filter_resonance: 1.5,
            filter_min_hz: 150.0,
            filter_max_hz: 10000.0,
            timing_bucket_width_ms: 0.25,
            timing_late_multiple: 3.0,
            varispeed_sinc_taps: 32,
            varispeed_sinc_phases: 256,
            key_lock_window_frames: 1536,
            key_lock_search_frames: 256,
            key_lock_correlation_decimation: 4,
            timing_callback_bucket_count: 200,
            timing_gap_bucket_count: 400,
            timing_enabled: 1,
        }
    }
}

#[repr(C)]
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct sh_engine_config {
    /// `sizeof(sh_engine_config)` as the caller knows it.
    pub struct_size: u32,
    pub sample_rate: u32,
    pub deck_count: u32,
    /// The most frames one `sh_render` call may ask for.
    pub max_block_frames: u32,
    /// Stereo frames the recording ring holds.
    pub tap_ring_frames: u32,
    /// Linear.
    pub headroom_gain: f32,
    pub limiter_ceiling_db: f32,
    pub limiter_lookahead_ms: f32,
    pub limiter_release_ms: f32,
    pub options: sh_options,
}

/// Two decks as the app runs them (headroom -6 dB, a ten second recording ring).
impl Default for sh_engine_config {
    fn default() -> Self {
        Self {
            struct_size: size_of::<Self>() as u32,
            sample_rate: 48_000,
            deck_count: 2,
            max_block_frames: 4800,
            tap_ring_frames: 480_000,
            headroom_gain: 10.0_f64.powf(-6.0 / 20.0) as f32,
            limiter_ceiling_db: -1.0,
            limiter_lookahead_ms: 1.5,
            limiter_release_ms: 80.0,
            options: sh_options::default(),
        }
    }
}

#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct sh_device_info {
    /// UTF-8, nul-terminated.
    pub name: [u8; 256],
    pub max_channels: u32,
    pub is_default: u32,
}

#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct sh_device_config {
    /// `sizeof(sh_device_config)` as the caller knows it.
    pub struct_size: u32,
    /// UTF-8, nul-terminated; empty for the default device.
    pub name: [u8; 256],
    /// 2 or 4.
    pub channels: u32,
    pub period_ms: u32,
    pub periods: u32,
}

/// Interleaved stereo audio lent to the library.
#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct sh_buffer {
    /// The caller's name for this loan: not 0, and not one that is still out.
    pub id: u64,
    pub samples: *const f32,
    /// Floats, not frames; even.
    pub sample_count: u64,
}

#[repr(C)]
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct sh_effect_param_info {
    pub effect: u32,
    pub param: u32,
    pub min: f64,
    pub max: f64,
    pub def: f64,
    /// `EffectParamCurve`: 0 linear, 1 logarithmic, 2 boolean.
    pub curve: u32,
}

/// One per deck; every field is 8 bytes. Read each with an acquiring load, `applied_seq` first.
#[repr(C)]
#[derive(Clone, Copy, Debug, Default)]
pub struct sh_deck_state {
    /// The last order applied for this deck.
    pub applied_seq: u64,
    /// A double's bits: interleaved-sample position.
    pub position_bits: u64,
    pub playing: u64,
    /// 0 none, 1 track, 2 stems.
    pub loaded: u64,
    pub length_samples: u64,
    /// A float's bits in the low half: the largest post-fader peak since taken. The reader exchanges it with 0.
    pub peak_bits: u64,
    /// The key lock path was used in the last buffer.
    pub stretched: u64,
}

#[repr(C)]
#[derive(Clone, Copy, Debug, Default)]
pub struct sh_engine_state {
    /// Odd while a buffer is being rendered.
    pub stamp_sequence: u64,
    /// `sh_now_ticks` at the end of the last buffer.
    pub stamp_ticks: u64,
    pub callbacks: u64,
    pub over_deadline: u64,
    pub late: u64,
    pub deadline_micros: u64,
    /// Linux thread id of the device callback; 0 until the first one.
    pub audio_thread_id: u64,
    /// 1 after a caught panic: the output is silence until the engine is destroyed.
    pub faulted: u64,
    pub orders_dropped: u64,
    pub tap_captured_frames: u64,
    pub tap_dropped_frames: u64,
    /// The last bus-level order applied.
    pub applied_seq: u64,
}

#[repr(C)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub struct sh_event {
    pub kind: u32,
    pub deck: u32,
    /// `SH_EV_BUFFER_RELEASED`: the buffer's id. `SH_EV_ORDER_DROPPED`: the order's number.
    pub a: u64,
    pub b: u64,
}

// ---- borrowed audio ----

/// The library's side of an [`sh_buffer`]. It cannot be copied, and handing it to `EventSender::release` consumes it,
/// so no slice of it can outlive the release. It belongs to one engine: never keep it anywhere that outlives that
/// engine (a static, a thread local), because destroy ends the loan.
pub struct BorrowedSamples {
    id: u64,
    samples: *const f32,
    len: usize,
}

// SAFETY: the pointer is only read, and `from_raw`'s contract keeps the memory valid and unchanged whichever thread
// holds this value.
unsafe impl Send for BorrowedSamples {}

impl BorrowedSamples {
    /// # Safety
    ///
    /// `samples` must be non-null, aligned for `f32` and point to `len` initialised floats (`len * 4 <= isize::MAX`)
    /// that stay allocated, at that address and unwritten until this value is released or the engine that holds it is
    /// destroyed.
    pub unsafe fn from_raw(id: u64, samples: *const f32, len: usize) -> Self {
        Self { id, samples, len }
    }

    pub fn id(&self) -> u64 {
        self.id
    }

    pub fn as_slice(&self) -> &[f32] {
        // SAFETY: `from_raw`'s contract; the slice borrows `self`, so it ends before `self` can be released.
        unsafe { std::slice::from_raw_parts(self.samples, self.len) }
    }
}

impl std::fmt::Debug for BorrowedSamples {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        write!(f, "BorrowedSamples(id {}, {} samples)", self.id, self.len)
    }
}

// ---- the engine handle ----

struct Host {
    orders: OrderWriter,
    control: ControlState,
    /// Ids lent and not yet polled back.
    borrowed: Vec<u64>,
}

/// Opaque to C. Shared by reference between the host's threads: everything that changes sits behind a lock that only
/// host threads take.
pub struct sh_engine {
    shared: Arc<Shared>,
    deck_count: u32,
    sample_rate: u32,
    max_block_frames: u32,
    host: Mutex<Host>,
    events: Mutex<EventReader>,
    tap: Mutex<TapReader>,
    /// `None` while a device or the test loop has it.
    sound: Mutex<Option<Box<SoundSide>>>,
    /// Lock order: `device` or `test_loop`, then `sound`; `events` or `tap`, then `host`.
    device: Mutex<DeviceHooks>,
    /// For tests: the sound thread that stands in for a device.
    test_loop: Mutex<Option<TestLoop>>,
}

const _: () = {
    const fn shared_between_threads<T: Send + Sync>() {}
    shared_between_threads::<sh_engine>();
};

/// A lock poisoned by a caught panic is still used: the panic was reported to the call that caused it.
fn lock<T>(mutex: &Mutex<T>) -> MutexGuard<'_, T> {
    mutex.lock().unwrap_or_else(PoisonError::into_inner)
}

impl sh_engine {
    /// For tests of the fault path: the next buffer panics. Not exported.
    #[doc(hidden)]
    pub fn request_test_panic(&self) {
        self.shared.request_test_panic();
    }

    fn new(config: &sh_engine_config) -> Result<Self, (i32, String)> {
        check_config(config).map_err(|text| (SH_ERR_ARG, text.to_string()))?;
        let o = &config.options;
        let (shared, state) = Shared::new(
            config.deck_count as usize,
            o.timing_bucket_width_ms,
            o.timing_callback_bucket_count as usize,
            o.timing_gap_bucket_count as usize,
        )
        .map_err(|_| (SH_ERR_ARG, "bad timing options".to_string()))?;
        let (order_writer, orders) = queue::channel(ORDER_CAPACITY);
        let (events, event_reader) = event_channel();
        let (tap, tap_reader) = tap_channel(config.tap_ring_frames as usize);
        let core = EngineCore::new(config).map_err(|text| (SH_ERR_ARG, text))?;
        let io = SoundIo {
            orders,
            events,
            tap,
            state,
        };
        Ok(Self {
            shared,
            deck_count: config.deck_count,
            sample_rate: config.sample_rate,
            max_block_frames: config.max_block_frames,
            host: Mutex::new(Host {
                orders: order_writer,
                control: ControlState::new(config),
                borrowed: Vec::with_capacity(SH_MAX_BORROWED_BUFFERS as usize),
            }),
            events: Mutex::new(event_reader),
            tap: Mutex::new(tap_reader),
            sound: Mutex::new(Some(Box::new(SoundSide::new(core, io)))),
            device: Mutex::new(DeviceHooks::new()),
            test_loop: Mutex::new(None),
        })
    }

    fn check_deck(&self, deck: u32) -> Result<(), i32> {
        if deck < self.deck_count {
            Ok(())
        } else {
            Err(fail(SH_ERR_ARG, "no such deck"))
        }
    }

    fn check_running(&self) -> Result<(), i32> {
        if self.shared.faulted() {
            Err(fail(
                SH_ERR_FAULTED,
                "the engine has faulted; destroy it and create another",
            ))
        } else {
            Ok(())
        }
    }

    /// Queues an order that carries no buffer, through the control side.
    fn send(&self, asked: OrderKind) -> Result<u64, i32> {
        self.send_after(asked, || {})
    }

    /// As [`Self::send`], running `prepare` once the order is sure to be taken and before it is queued.
    fn send_after(&self, asked: OrderKind, prepare: impl FnOnce()) -> Result<u64, i32> {
        let deck = asked.deck();
        if let Some(deck) = deck {
            self.check_deck(deck)?;
        }
        self.check_running()?;
        let mut host = lock(&self.host);
        // Checked before the control side changes what it remembers.
        let room = if asked.may_expand() { MAX_BATCH } else { 1 };
        if !host.orders.has_room(room) {
            return Err(queue_full());
        }
        prepare();
        let mut batch = Batch::new();
        host.control.translate(asked, &mut batch);
        host.orders
            .push_batch(batch, deck)
            .map_err(|_| queue_full())
    }

    /// Queues an order that lends `buffers`. Nothing is lent unless this returns `Ok`.
    fn lend(
        &self,
        deck: u32,
        buffers: &[sh_buffer],
        order: impl FnOnce() -> OrderKind,
    ) -> Result<u64, i32> {
        self.check_deck(deck)?;
        self.check_running()?;
        let mut host = lock(&self.host);
        if host.borrowed.len() + buffers.len() > SH_MAX_BORROWED_BUFFERS as usize {
            return Err(fail(SH_ERR_STATE, "too many buffers out; poll the events"));
        }
        for (index, buffer) in buffers.iter().enumerate() {
            let repeated = buffers.iter().take(index).any(|b| b.id == buffer.id);
            if repeated || host.borrowed.contains(&buffer.id) {
                return Err(fail(SH_ERR_ARG, "that buffer id is still out"));
            }
        }
        let seq = host.orders.push(order()).map_err(|_| queue_full())?;
        host.borrowed.extend(buffers.iter().map(|b| b.id));
        Ok(seq)
    }
}

fn queue_full() -> i32 {
    fail(SH_ERR_QUEUE_FULL, "the order queue is full")
}

fn check_config(config: &sh_engine_config) -> Result<(), &'static str> {
    let o = &config.options;
    if !(8_000..=384_000).contains(&config.sample_rate) {
        return Err("sample_rate out of range");
    }
    if !(1..=SH_MAX_DECKS).contains(&config.deck_count) {
        return Err("deck_count out of range");
    }
    if !(1..=65_536).contains(&config.max_block_frames) {
        return Err("max_block_frames out of range");
    }
    if !(1..=23_040_000).contains(&config.tap_ring_frames) {
        return Err("tap_ring_frames out of range");
    }
    let buckets = 1..=100_000;
    if !buckets.contains(&o.timing_callback_bucket_count)
        || !buckets.contains(&o.timing_gap_bucket_count)
        || !(o.timing_bucket_width_ms > 0.0 && o.timing_bucket_width_ms.is_finite())
    {
        return Err("bad timing options");
    }
    Ok(())
}

/// Checks a caller's buffer and takes it on.
///
/// # Safety
///
/// As [`sh_deck_load_track`]'s buffer rule.
unsafe fn borrow(buffer: &sh_buffer) -> Result<BorrowedSamples, i32> {
    let len = usize::try_from(buffer.sample_count).ok();
    let len = len.filter(|len| len.is_multiple_of(2) && *len <= isize::MAX as usize / 4);
    match len {
        Some(len) if buffer.id != 0 && !buffer.samples.is_null() && buffer.samples.is_aligned() => {
            // SAFETY: non-null, aligned and in range are checked above; validity until release is the caller's promise.
            Ok(unsafe { BorrowedSamples::from_raw(buffer.id, buffer.samples, len) })
        }
        _ => Err(fail(SH_ERR_ARG, "bad buffer")),
    }
}

/// Writes `value` unless `out` is null.
///
/// # Safety
///
/// `out` is null or valid for one write of `T`.
unsafe fn store<T>(out: *mut T, value: T) {
    if !out.is_null() {
        // SAFETY: not null, and the caller's promise.
        unsafe { out.write(value) };
    }
}

/// Runs `body` on the engine behind the handle.
///
/// # Safety
///
/// `engine` is null or a handle from `sh_engine_create` that `sh_engine_destroy` has not been called on, and is not
/// being called on during this call.
unsafe fn with_engine(engine: *mut sh_engine, body: impl FnOnce(&sh_engine) -> i32) -> i32 {
    guard(|| {
        // SAFETY: the caller's promise. Only a shared reference is made, so calls on several threads may overlap.
        match unsafe { engine.as_ref() } {
            Some(engine) => body(engine),
            None => fail(SH_ERR_ARG, "null engine"),
        }
    })
}

/// The shared tail of the order functions.
///
/// # Safety
///
/// As [`with_engine`], and `out_seq` is null or valid for one write.
unsafe fn order(engine: *mut sh_engine, out_seq: *mut u64, asked: OrderKind) -> i32 {
    let body = |engine: &sh_engine| match engine.send(asked) {
        Ok(seq) => {
            // SAFETY: the caller's promise about `out_seq`.
            unsafe { store(out_seq, seq) };
            SH_OK
        }
        Err(code) => code,
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

// ---- version ----

#[unsafe(no_mangle)]
pub extern "C" fn sh_abi_version() -> u32 {
    guard_or(0, || SH_ABI_VERSION)
}

/// Writes the size of each struct: options, engine config, device info, device config, buffer, effect param info, deck
/// state, engine state, event. `count` must be `SH_STRUCT_COUNT`.
///
/// # Safety
///
/// `out_sizes` is null or valid for `count` writes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_abi_sizes(out_sizes: *mut u32, count: u32) -> i32 {
    guard(|| {
        let sizes: [usize; SH_STRUCT_COUNT as usize] = [
            size_of::<sh_options>(),
            size_of::<sh_engine_config>(),
            size_of::<sh_device_info>(),
            size_of::<sh_device_config>(),
            size_of::<sh_buffer>(),
            size_of::<sh_effect_param_info>(),
            size_of::<sh_deck_state>(),
            size_of::<sh_engine_state>(),
            size_of::<sh_event>(),
        ];
        if out_sizes.is_null() || count != SH_STRUCT_COUNT {
            return fail(SH_ERR_VERSION, "wrong struct count");
        }
        for (index, size) in sizes.into_iter().enumerate() {
            // SAFETY: not null, `index < count`, and the caller gave room for `count`.
            unsafe { out_sizes.add(index).write(size as u32) };
        }
        SH_OK
    })
}

// ---- errors ----

/// The calling thread's last error text, nul-terminated; valid until that thread's next call into the library.
#[unsafe(no_mangle)]
pub extern "C" fn sh_last_error() -> *const c_char {
    guard_or(c"".as_ptr(), last_error_ptr)
}

// ---- engine ----

/// Allocates an engine and writes its handle to `out`, which is null on failure.
///
/// # Safety
///
/// `config` is null or points to a struct whose first field gives its true size; `out` is null or valid for one write.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_engine_create(
    config: *const sh_engine_config,
    out: *mut *mut sh_engine,
) -> i32 {
    guard(|| {
        if config.is_null() || out.is_null() {
            return fail(SH_ERR_ARG, "null argument");
        }
        // SAFETY: `out` is not null and the caller's promise.
        unsafe { out.write(std::ptr::null_mut()) };
        // SAFETY: `config` is not null and starts with its size.
        let size = unsafe { config.cast::<u32>().read() };
        if (size as usize) < size_of::<sh_engine_config>() {
            return fail(SH_ERR_VERSION, "sh_engine_config is too small");
        }
        // SAFETY: the caller says the struct is at least as large as ours, and every field accepts any bit pattern.
        let config = unsafe { config.read() };
        match sh_engine::new(&config) {
            Ok(engine) => {
                // SAFETY: as above.
                unsafe { out.write(Box::into_raw(Box::new(engine))) };
                SH_OK
            }
            Err((code, text)) => fail(code, &text),
        }
    })
}

/// Stops the device (or the test loop) and frees the engine. Every buffer is given back by the time it returns; no release events follow.
///
/// # Safety
///
/// `engine` is null or a live handle that no other thread is using, or will use again. The state pointers die with it.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_engine_destroy(engine: *mut sh_engine) -> i32 {
    guard(|| {
        if engine.is_null() {
            return fail(SH_ERR_ARG, "null engine");
        }
        // SAFETY: the handle came from `Box::into_raw` in create, and the caller gives it up.
        let engine = unsafe { Box::from_raw(engine) };
        // The device thread leaves the callback before the sound side, and the buffers in it, are dropped.
        let sound = lock(&engine.device).stop();
        drop(sound);
        let test_loop = lock(&engine.test_loop).take();
        drop(test_loop.and_then(TestLoop::stop));
        drop(engine);
        SH_OK
    })
}

// ---- device ----

/// Writes up to `capacity` devices and their total to `out_count`.
///
/// # Safety
///
/// `engine` as for every call; `out` is null or valid for `capacity` writes; `out_count` is null or valid for one.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_devices_list(
    engine: *mut sh_engine,
    out: *mut sh_device_info,
    capacity: u32,
    out_count: *mut u32,
) -> i32 {
    let body = |engine: &sh_engine| {
        if out.is_null() && capacity > 0 {
            return fail(SH_ERR_ARG, "null output");
        }
        let devices = match lock(&engine.device).list() {
            Ok(devices) => devices,
            Err((code, text)) => return fail(code, &text),
        };
        for (index, device) in devices.iter().take(capacity as usize).enumerate() {
            // SAFETY: `index < capacity`, and `out` is not null when capacity is above 0.
            unsafe { out.add(index).write(*device) };
        }
        // SAFETY: the caller's promise.
        unsafe { store(out_count, devices.len() as u32) };
        SH_OK
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

/// Opens and starts the device. While it runs, `sh_render` returns `SH_ERR_STATE`.
///
/// # Safety
///
/// `engine` as for every call; `config` is null or points to a struct whose first field gives its true size.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_device_start(
    engine: *mut sh_engine,
    config: *const sh_device_config,
) -> i32 {
    let body = |engine: &sh_engine| {
        if config.is_null() {
            return fail(SH_ERR_ARG, "null config");
        }
        // SAFETY: not null and starts with its size.
        let size = unsafe { config.cast::<u32>().read() };
        if (size as usize) < size_of::<sh_device_config>() {
            return fail(SH_ERR_VERSION, "sh_device_config is too small");
        }
        // SAFETY: large enough, and every field accepts any bit pattern.
        let config = unsafe { config.read() };
        if !matches!(config.channels, 2 | 4) || !config.name.contains(&0) {
            return fail(SH_ERR_ARG, "bad device config");
        }
        if engine.sample_rate != crate::device::SAMPLE_RATE {
            return fail(SH_ERR_ARG, "a device runs at 48000 Hz only");
        }
        if let Err(code) = engine.check_running() {
            return code;
        }
        let mut device = lock(&engine.device);
        let Some(sound) = lock(&engine.sound).take() else {
            return fail(
                SH_ERR_STATE,
                "the device or the test loop is already running",
            );
        };
        match device.start(&config, sound) {
            Ok(()) => SH_OK,
            Err((sound, (code, text))) => {
                *lock(&engine.sound) = Some(sound);
                fail(code, &text)
            }
        }
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

/// Stops the device. Does nothing when none is running.
///
/// # Safety
///
/// `engine` as for every call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_device_stop(engine: *mut sh_engine) -> i32 {
    let body = |engine: &sh_engine| {
        let mut device = lock(&engine.device);
        if let Some(sound) = device.stop() {
            *lock(&engine.sound) = Some(sound);
        }
        SH_OK
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

// ---- test loop ----

/// **For tests only; the app never calls it.** Runs the engine on a plain thread of normal priority, with no sound
/// card: one buffer of `frames` frames and `channels` channels (2 or 4) every `frames / sample_rate` seconds, thrown
/// away. It takes the sound side as `sh_device_start` does, so until `sh_test_loop_stop`, `sh_render`,
/// `sh_device_start` and a second start return `SH_ERR_STATE`. `audio_thread_id` stays 0.
///
/// # Safety
///
/// `engine` as for every call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_test_loop_start(
    engine: *mut sh_engine,
    frames: u32,
    channels: u32,
) -> i32 {
    let body = |engine: &sh_engine| {
        if frames == 0 || frames > engine.max_block_frames || !matches!(channels, 2 | 4) {
            return fail(SH_ERR_ARG, "bad block size");
        }
        if let Err(code) = engine.check_running() {
            return code;
        }
        let mut test_loop = lock(&engine.test_loop);
        let Some(sound) = lock(&engine.sound).take() else {
            return fail(
                SH_ERR_STATE,
                "the device or the test loop is already running",
            );
        };
        match TestLoop::start(sound, frames, channels, engine.sample_rate) {
            Ok(started) => {
                *test_loop = Some(started);
                SH_OK
            }
            Err((sound, text)) => {
                *lock(&engine.sound) = Some(sound);
                fail(SH_ERR_STATE, &text)
            }
        }
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

/// **For tests only; the app never calls it.** Stops the loop of `sh_test_loop_start` and waits for its thread;
/// `SH_ERR_STATE` if none is running.
///
/// # Safety
///
/// `engine` as for every call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_test_loop_stop(engine: *mut sh_engine) -> i32 {
    let body = |engine: &sh_engine| {
        let mut test_loop = lock(&engine.test_loop);
        let Some(running) = test_loop.take() else {
            return fail(SH_ERR_STATE, "no test loop is running");
        };
        let Some(sound) = running.stop() else {
            return fail(SH_ERR_PANIC, "the test loop's thread died");
        };
        *lock(&engine.sound) = Some(sound);
        SH_OK
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

// ---- offline render ----

/// Renders `frames` frames of `channels` interleaved channels into `interleaved`, by the path the device uses.
///
/// # Safety
///
/// `engine` as for every call; `interleaved` is valid for `frames * channels` writes of initialised memory, and is not
/// one of the lent buffers.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_render(
    engine: *mut sh_engine,
    interleaved: *mut f32,
    frames: u32,
    channels: u32,
) -> i32 {
    let body = |engine: &sh_engine| {
        if !(1..=32).contains(&channels) || frames > engine.max_block_frames {
            return fail(SH_ERR_ARG, "bad block size");
        }
        let len = frames as usize * channels as usize;
        let out: &mut [f32] = if len == 0 {
            &mut []
        } else if interleaved.is_null() || !interleaved.is_aligned() {
            return fail(SH_ERR_ARG, "bad output buffer");
        } else {
            // SAFETY: not null, aligned, and the caller's promise of `len` floats that nothing else touches now.
            unsafe { std::slice::from_raw_parts_mut(interleaved, len) }
        };
        // Never waits: a second renderer is a mistake to report, not to queue.
        let mut slot = match engine.sound.try_lock() {
            Ok(slot) => slot,
            Err(TryLockError::Poisoned(poisoned)) => poisoned.into_inner(),
            Err(TryLockError::WouldBlock) => {
                return fail(SH_ERR_STATE, "another thread is rendering");
            }
        };
        let Some(sound) = slot.as_mut() else {
            return fail(SH_ERR_STATE, "the device or the test loop is running");
        };
        match sound.render(out, channels as usize) {
            SH_OK => SH_OK,
            code => fail(code, "the engine has faulted; see sh_fault_text"),
        }
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

// ---- buffers ----

/// Lends the deck a track.
///
/// # Safety
///
/// `engine` as for every call; `out_seq` is null or valid for one write. **The buffer rule:** if the call returns
/// `SH_OK`, `track.samples` must stay allocated, unmoved and unwritten until `SH_EV_BUFFER_RELEASED` with `track.id`
/// has been polled, or `sh_engine_destroy` has returned. On any other result nothing is kept.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_load_track(
    engine: *mut sh_engine,
    deck: u32,
    track: sh_buffer,
    out_seq: *mut u64,
) -> i32 {
    let body = |engine: &sh_engine| {
        // SAFETY: the buffer rule above.
        let samples = match unsafe { borrow(&track) } {
            Ok(samples) => samples,
            Err(code) => return code,
        };
        let sent = engine.lend(deck, &[track], move || OrderKind::LoadTrack {
            deck,
            track: samples,
        });
        match sent {
            Ok(seq) => {
                // SAFETY: the caller's promise about `out_seq`.
                unsafe { store(out_seq, seq) };
                SH_OK
            }
            Err(code) => code,
        }
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

/// Lends the deck its four stems (drums, vocals, bass, other), to take over from the track at the playhead; with `now`
/// non-zero (the deck is not playing) without waiting for the next read.
///
/// # Safety
///
/// `engine` and `out_seq` as above; `stems` is null or points to 4 structs, each under the buffer rule of
/// [`sh_deck_load_track`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_switch_to_stems(
    engine: *mut sh_engine,
    deck: u32,
    stems: *const sh_buffer,
    now: u32,
    out_seq: *mut u64,
) -> i32 {
    let body = |engine: &sh_engine| {
        if stems.is_null() {
            return fail(SH_ERR_ARG, "null stems");
        }
        // SAFETY: not null, and the caller says there are four.
        let buffers = unsafe { stems.cast::<[sh_buffer; STEM_COUNT]>().read() };
        // SAFETY: the buffer rule, for each of the four.
        let taken = buffers.each_ref().map(|buffer| unsafe { borrow(buffer) });
        let [Ok(a), Ok(b), Ok(c), Ok(d)] = taken else {
            // `borrow` has set the error text; dropping the others keeps nothing.
            return SH_ERR_ARG;
        };
        let sent = engine.lend(deck, &buffers, move || OrderKind::SwitchToStems {
            deck,
            stems: [a, b, c, d],
            now: now != 0,
        });
        match sent {
            Ok(seq) => {
                // SAFETY: the caller's promise about `out_seq`.
                unsafe { store(out_seq, seq) };
                SH_OK
            }
            Err(code) => code,
        }
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

/// Takes the track off the deck; its buffers come back as release events.
///
/// # Safety
///
/// `engine` as for every call; `out_seq` is null or valid for one write. The same holds for each function below that
/// takes these two.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_unload(
    engine: *mut sh_engine,
    deck: u32,
    out_seq: *mut u64,
) -> i32 {
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::Unload { deck }) }
}

// ---- orders ----

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_play(
    engine: *mut sh_engine,
    deck: u32,
    playing: u32,
    out_seq: *mut u64,
) -> i32 {
    let playing = playing != 0;
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::Play { deck, playing }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_seek(
    engine: *mut sh_engine,
    deck: u32,
    sample: u64,
    out_seq: *mut u64,
) -> i32 {
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::Seek { deck, sample }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_speed(
    engine: *mut sh_engine,
    deck: u32,
    speed: f32,
    out_seq: *mut u64,
) -> i32 {
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::Speed { deck, speed }) }
}

/// The tempo fader's speed, which the beat gate follows. It starts at 1; a not-a-number is ignored.
///
/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_tempo_speed(
    engine: *mut sh_engine,
    deck: u32,
    speed: f32,
    out_seq: *mut u64,
) -> i32 {
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::TempoSpeed { deck, speed }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_key_lock(
    engine: *mut sh_engine,
    deck: u32,
    on: u32,
    out_seq: *mut u64,
) -> i32 {
    let on = on != 0;
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::KeyLock { deck, on }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_loop(
    engine: *mut sh_engine,
    deck: u32,
    active: u32,
    start_sample: u64,
    end_sample: u64,
    out_seq: *mut u64,
) -> i32 {
    let bounds = (active != 0).then_some(LoopBounds {
        start: start_sample,
        end: end_sample,
    });
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::Loop { deck, bounds }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_stem_gain(
    engine: *mut sh_engine,
    deck: u32,
    stem: u32,
    gain: f32,
    out_seq: *mut u64,
) -> i32 {
    if stem as usize >= STEM_COUNT {
        return guard(|| fail(SH_ERR_ARG, "no such stem"));
    }
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::StemGain { deck, stem, gain }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_master_gain(
    engine: *mut sh_engine,
    deck: u32,
    gain: f32,
    out_seq: *mut u64,
) -> i32 {
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::MasterGain { deck, gain }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_cue(
    engine: *mut sh_engine,
    deck: u32,
    on: u32,
    out_seq: *mut u64,
) -> i32 {
    let on = on != 0;
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::Cue { deck, on }) }
}

/// `effect` is the chain position, 0 trim to 9 filter. Parameter 100 is the wet/dry mix.
///
/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_effect_param(
    engine: *mut sh_engine,
    deck: u32,
    effect: u32,
    param: u32,
    value: f64,
    out_seq: *mut u64,
) -> i32 {
    let Some(&effect) = EffectKind::CHAIN.get(effect as usize) else {
        return guard(|| fail(SH_ERR_ARG, "no such effect"));
    };
    let asked = OrderKind::EffectParam {
        deck,
        effect,
        param,
        value,
    };
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, asked) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_effect_tempo(
    engine: *mut sh_engine,
    deck: u32,
    bpm: f64,
    out_seq: *mut u64,
) -> i32 {
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::EffectTempo { deck, bpm }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_set_grid(
    engine: *mut sh_engine,
    deck: u32,
    has_grid: u32,
    anchor_sec: f64,
    beat_period_sec: f64,
    out_seq: *mut u64,
) -> i32 {
    let asked = OrderKind::Grid {
        deck,
        anchor_sec: (has_grid != 0).then_some(anchor_sec),
        beat_period_sec,
    };
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, asked) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_reset_effect(
    engine: *mut sh_engine,
    deck: u32,
    effect: u32,
    out_seq: *mut u64,
) -> i32 {
    let effect = if effect == SH_ALL_EFFECTS {
        None
    } else if let Some(&kind) = EffectKind::CHAIN.get(effect as usize) {
        Some(kind)
    } else {
        return guard(|| fail(SH_ERR_ARG, "no such effect"));
    };
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::EffectReset { deck, effect }) }
}

/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_bus_set_master_cue(
    engine: *mut sh_engine,
    on: u32,
    out_seq: *mut u64,
) -> i32 {
    let on = on != 0;
    // SAFETY: the caller's promise.
    unsafe { order(engine, out_seq, OrderKind::MasterCue { on }) }
}

/// `set` 0: the MIX knob has not been turned, and `cue` and `master` are ignored.
///
/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_bus_set_headphone_mix(
    engine: *mut sh_engine,
    set: u32,
    cue: f32,
    master: f32,
    out_seq: *mut u64,
) -> i32 {
    guard(|| {
        let mix = (set != 0).then(|| HeadphoneMix::new(cue, master));
        // SAFETY: the caller's promise.
        unsafe { order(engine, out_seq, OrderKind::HeadphoneMix { mix }) }
    })
}

/// Arming throws away what is still in the recording ring and starts both frame counts again.
///
/// # Safety
///
/// As [`sh_deck_unload`].
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_tap_arm(engine: *mut sh_engine, on: u32, out_seq: *mut u64) -> i32 {
    let on = on != 0;
    let body = |engine: &sh_engine| {
        // Held over the send, so that no read falls between the clear and the order.
        let mut tap = lock(&engine.tap);
        // Before the order is queued: afterwards the sound thread may already be writing the new recording. Not when the
        // order is refused: the recording made so far stays.
        let clear = || {
            if on {
                tap.clear();
            }
        };
        match engine.send_after(OrderKind::TapArm { on }, clear) {
            Ok(seq) => {
                // SAFETY: the caller's promise about `out_seq`.
                unsafe { store(out_seq, seq) };
                SH_OK
            }
            Err(code) => code,
        }
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

// ---- effect table ----

/// Writes up to `capacity` rows, in chain order, and their total to `out_count`. Needs no engine.
///
/// # Safety
///
/// `out` is null or valid for `capacity` writes; `out_count` is null or valid for one.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_effect_params(
    out: *mut sh_effect_param_info,
    capacity: u32,
    out_count: *mut u32,
) -> i32 {
    guard(|| {
        if out.is_null() && capacity > 0 {
            return fail(SH_ERR_ARG, "null output");
        }
        let rows = EffectKind::CHAIN
            .into_iter()
            .flat_map(|kind| kind.params().iter().map(move |p| (kind, p)));
        let mut total = 0u32;
        for (kind, p) in rows {
            if total < capacity {
                let info = sh_effect_param_info {
                    effect: kind as u32,
                    param: p.id,
                    min: p.min,
                    max: p.max,
                    def: p.default,
                    curve: p.curve as u32,
                };
                // SAFETY: `total < capacity`, and `out` is not null when capacity is above 0.
                unsafe { out.add(total as usize).write(info) };
            }
            total += 1;
        }
        // SAFETY: the caller's promise.
        unsafe { store(out_count, total) };
        SH_OK
    })
}

// ---- state ----

/// The engine's state block; null for a null engine. Read only, valid until destroy.
///
/// # Safety
///
/// `engine` as for every call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_engine_state_ptr(engine: *mut sh_engine) -> *const sh_engine_state {
    guard_or(std::ptr::null(), || {
        // SAFETY: the caller's promise; a shared reference only.
        match unsafe { engine.as_ref() } {
            Some(engine) => engine.shared.engine_state_ptr(),
            None => {
                fail(SH_ERR_ARG, "null engine");
                std::ptr::null()
            }
        }
    })
}

/// One deck's state block; null for a null engine or no such deck. Read only except `peak_bits`, valid until destroy.
///
/// # Safety
///
/// `engine` as for every call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_deck_state_ptr(
    engine: *mut sh_engine,
    deck: u32,
) -> *const sh_deck_state {
    guard_or(std::ptr::null(), || {
        // SAFETY: the caller's promise; a shared reference only.
        let found = unsafe { engine.as_ref() }
            .and_then(|engine| engine.shared.deck_state_ptr(deck as usize));
        found.unwrap_or_else(|| {
            fail(SH_ERR_ARG, "null engine or no such deck");
            std::ptr::null()
        })
    })
}

/// Copies both histograms (as many buckets as fit) and their maxima in ms: duration, then gap.
///
/// # Safety
///
/// `engine` as for every call; each output is null or valid for its count of writes; `out_max_ms` for 2.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_timing_snapshot(
    engine: *mut sh_engine,
    duration_buckets: *mut u64,
    d_count: u32,
    gap_buckets: *mut u64,
    g_count: u32,
    out_max_ms: *mut f64,
) -> i32 {
    let body = |engine: &sh_engine| {
        let outputs = [
            (engine.shared.durations(), duration_buckets, d_count),
            (engine.shared.gaps(), gap_buckets, g_count),
        ];
        for (index, (histogram, out, count)) in outputs.into_iter().enumerate() {
            if !out.is_null() && count > 0 {
                // No slice is made of the caller's memory, which may be uninitialised.
                let mut copy = vec![0u64; (count as usize).min(100_001)];
                let written = histogram.copy_into(&mut copy).min(copy.len());
                // SAFETY: `written <= count`, the caller's room, and `copy` is ours, so they do not overlap.
                unsafe { std::ptr::copy_nonoverlapping(copy.as_ptr(), out, written) };
            }
            if !out_max_ms.is_null() {
                // SAFETY: the caller gave room for 2 and `index < 2`.
                unsafe { out_max_ms.add(index).write(histogram.max_ms()) };
            }
        }
        SH_OK
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

/// `CLOCK_MONOTONIC` in nanoseconds, the clock of .NET's `Stopwatch` on Linux.
#[unsafe(no_mangle)]
pub extern "C" fn sh_now_ticks() -> u64 {
    guard_or(0, now_ticks)
}

/// The engine's clock. Does not allocate, lock or block.
pub fn now_ticks() -> u64 {
    #[repr(C)]
    struct Timespec {
        seconds: i64,
        nanoseconds: i64,
    }
    const CLOCK_MONOTONIC: i32 = 1;
    unsafe extern "C" {
        fn clock_gettime(clock: i32, time: *mut Timespec) -> i32;
    }
    // Both fields are 64 bits only on a 64-bit target.
    const _: () = assert!(size_of::<usize>() == 8);
    let mut time = Timespec {
        seconds: 0,
        nanoseconds: 0,
    };
    // SAFETY: `time` is a valid, writable `struct timespec` of 64-bit Linux.
    let status = unsafe { clock_gettime(CLOCK_MONOTONIC, &mut time) };
    if status != 0 {
        return 0;
    }
    time.seconds as u64 * 1_000_000_000 + time.nanoseconds as u64
}

// ---- events and tap ----

/// Writes up to `capacity` waiting events, oldest first from the sound thread, and the number written to `out_count`.
/// Polling a release is what ends that loan.
///
/// # Safety
///
/// `engine` as for every call; `out` is null or valid for `capacity` writes; `out_count` is null or valid for one.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_events_poll(
    engine: *mut sh_engine,
    out: *mut sh_event,
    capacity: u32,
    out_count: *mut u32,
) -> i32 {
    let body = |engine: &sh_engine| {
        if out.is_null() && capacity > 0 {
            return fail(SH_ERR_ARG, "null output");
        }
        let mut events = lock(&engine.events);
        let mut written = 0u32;
        let mut put = |event: sh_event| {
            // SAFETY: called only while `written < capacity`, and `out` is not null then.
            unsafe { out.add(written as usize).write(event) };
            written += 1;
            written
        };
        let flag = |kind| sh_event {
            kind,
            ..sh_event::default()
        };
        let mut count = 0;
        if count < capacity && engine.shared.take_fault_event() {
            count = put(flag(SH_EV_FAULT));
        }
        if count < capacity && engine.shared.take_device_lost() {
            count = put(flag(SH_EV_DEVICE_LOST));
        }
        while count < capacity {
            let Some(event) = events.pop() else { break };
            if event.kind == SH_EV_BUFFER_RELEASED {
                lock(&engine.host).borrowed.retain(|&id| id != event.a);
            }
            count = put(event);
        }
        // SAFETY: the caller's promise.
        unsafe { store(out_count, count) };
        SH_OK
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

/// Takes up to `capacity_frames` stereo frames from the recording ring.
///
/// # Safety
///
/// `engine` as for every call; `stereo` is null or valid for `2 * capacity_frames` writes; `out_frames` is null or
/// valid for one.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_tap_read(
    engine: *mut sh_engine,
    stereo: *mut f32,
    capacity_frames: u32,
    out_frames: *mut u32,
) -> i32 {
    let body = |engine: &sh_engine| {
        if stereo.is_null() && capacity_frames > 0 {
            return fail(SH_ERR_ARG, "null output");
        }
        let frames = lock(&engine.tap).read(capacity_frames as usize, |index, sample| {
            // SAFETY: `index < 2 * frames <= 2 * capacity_frames`, and `stereo` is not null when that is above 0.
            unsafe { stereo.add(index).write(sample) };
        });
        // SAFETY: the caller's promise.
        unsafe { store(out_frames, frames as u32) };
        SH_OK
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}

/// Copies the text of the sound thread's fault into `out`, cut to fit and nul-terminated; empty if there is none.
///
/// # Safety
///
/// `engine` as for every call; `out` is null or valid for `capacity` writes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn sh_fault_text(
    engine: *mut sh_engine,
    out: *mut c_char,
    capacity: u32,
) -> i32 {
    let body = |engine: &sh_engine| {
        if out.is_null() || capacity == 0 {
            return fail(SH_ERR_ARG, "no room");
        }
        let mut text = [0u8; crate::state::FAULT_TEXT_CAPACITY];
        let room = (capacity as usize - 1).min(text.len());
        let len = engine.shared.fault_text(&mut text[..room]);
        // SAFETY: `len <= capacity - 1`, the caller's room, and `text` is ours.
        unsafe { std::ptr::copy_nonoverlapping(text.as_ptr(), out.cast::<u8>(), len) };
        // SAFETY: as above, `len < capacity`.
        unsafe { out.add(len).write(0) };
        SH_OK
    };
    // SAFETY: the caller's promise about `engine`.
    unsafe { with_engine(engine, body) }
}
