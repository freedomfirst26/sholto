//! The functions of `shim.c`.

use std::ffi::{c_char, c_int, c_void};

/// `struct shd`, seen only through pointers.
#[repr(C)]
pub struct RawCard {
    _opaque: [u8; 0],
}

pub type FillFn = unsafe extern "C" fn(*mut c_void, *mut f32, u32, u32);
pub type GoneFn = unsafe extern "C" fn(*mut c_void);

unsafe extern "C" {
    pub fn shd_new() -> *mut RawCard;
    pub fn shd_free(card: *mut RawCard);
    pub fn shd_error_text(result: c_int) -> *const c_char;
    pub fn shd_context_init(card: *mut RawCard, null_backend: c_int) -> c_int;
    pub fn shd_count(card: *const RawCard) -> u32;
    pub fn shd_name(card: *const RawCard, index: u32) -> *const c_char;
    pub fn shd_is_default(card: *const RawCard, index: u32) -> c_int;
    pub fn shd_max_channels(card: *mut RawCard, index: u32) -> u32;
    pub fn shd_open(
        card: *mut RawCard,
        index: u32,
        channels: u32,
        sample_rate: u32,
        period_ms: u32,
        periods: u32,
        fill: FillFn,
        gone: GoneFn,
        user: *mut c_void,
    ) -> c_int;
    pub fn shd_thread_id() -> u64;
    pub fn shd_denormals_off() -> u32;
    pub fn shd_denormals_restore(previous: u32);
    pub fn shd_sleep_until(nanoseconds: u64);
}
