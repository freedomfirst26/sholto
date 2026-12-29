//! What a thread that plays in real time asks of the C side, for sound threads other than the device's own.

use std::marker::PhantomData;

use crate::device::ffi;

/// Flush-to-zero and denormals-are-zero on this thread, as in the device callback, until dropped.
pub struct DenormalsOff {
    previous: u32,
    /// The setting is the thread's, so the value must not move to another.
    _this_thread: PhantomData<*const ()>,
}

impl DenormalsOff {
    #[allow(clippy::new_without_default)]
    pub fn new() -> Self {
        Self {
            // SAFETY: changes only this thread's float control, and returns what it was.
            previous: unsafe { ffi::shd_denormals_off() },
            _this_thread: PhantomData,
        }
    }
}

impl Drop for DenormalsOff {
    fn drop(&mut self) {
        // SAFETY: the value `shd_denormals_off` returned on this same thread.
        unsafe { ffi::shd_denormals_restore(self.previous) };
    }
}

/// Sleeps until [`crate::abi::now_ticks`] reaches `ticks`. No allocation.
pub(crate) fn sleep_until(ticks: u64) {
    // SAFETY: takes a number and only sleeps.
    unsafe { ffi::shd_sleep_until(ticks) };
}
