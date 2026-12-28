//! A running device and what its thread owns.

use std::cell::UnsafeCell;
use std::ffi::c_void;
use std::ptr::NonNull;
use std::sync::Arc;
use std::sync::atomic::{AtomicBool, AtomicU32, Ordering};

use crate::abi::sh_device_config;
use crate::device::card::Card;
use crate::device::ffi;
use crate::device::{Backend, DeviceError};
use crate::sound::SoundSide;
use crate::state::Shared;

/// What the callbacks are given.
pub(super) struct Link {
    /// The callback's alone while the device exists; taken back after its thread has gone.
    sound: UnsafeCell<Option<Box<SoundSide>>>,
    shared: Arc<Shared>,
    /// A stop was asked for, so the device going quiet is not a loss.
    stopping: AtomicBool,
    announced: AtomicBool,
    /// The CPU's float control register as the first callback saw it.
    float_control: AtomicU32,
}

impl Link {
    pub(super) fn new(mut sound: Box<SoundSide>) -> Self {
        // A new device has a new thread; 0 until its first callback says which.
        sound.set_audio_thread_id(0);
        Self {
            shared: sound.shared_handle(),
            sound: UnsafeCell::new(Some(sound)),
            stopping: AtomicBool::new(false),
            announced: AtomicBool::new(false),
            float_control: AtomicU32::new(0),
        }
    }

    pub(super) fn float_control(&self) -> u32 {
        self.float_control.load(Ordering::Acquire)
    }
}

/// The CPU's MXCSR; 0 where there is none.
fn float_control() -> u32 {
    #[cfg(target_arch = "x86_64")]
    {
        let mut value = 0u32;
        // SAFETY: stores the register into a local and touches nothing else.
        unsafe {
            std::arch::asm!("stmxcsr [{}]", in(reg) &raw mut value, options(nostack, preserves_flags));
        }
        value
    }
    #[cfg(not(target_arch = "x86_64"))]
    {
        0
    }
}

/// The data callback. Nothing here or under it may allocate, lock, block or print. A panic in the engine is caught by
/// [`SoundSide::render`], which gives silence from then on.
///
/// # Safety
///
/// `user` points to a live [`Link`], `output` to `frames * channels` floats, and no other call is running on the same
/// `Link`.
pub(super) unsafe extern "C" fn fill(
    user: *mut c_void,
    output: *mut f32,
    frames: u32,
    channels: u32,
) {
    let len = frames as usize * channels as usize;
    if output.is_null() || len == 0 {
        return;
    }
    // SAFETY: the caller's promise.
    let link = unsafe { &*user.cast::<Link>() };
    // SAFETY: the caller's promise of `len` floats.
    let out = unsafe { std::slice::from_raw_parts_mut(output, len) };
    // SAFETY: only this function reaches the cell while the device exists, one call at a time.
    let Some(sound) = (unsafe { &mut *link.sound.get() }) else {
        out.fill(0.0);
        return;
    };
    if !link.announced.load(Ordering::Relaxed) {
        link.announced.store(true, Ordering::Relaxed);
        link.float_control.store(float_control(), Ordering::Release);
        // SAFETY: takes nothing and only asks the kernel for the caller's id.
        sound.set_audio_thread_id(unsafe { ffi::shd_thread_id() });
    }
    // A fault is published in the state block and as an event; there is nothing to do with the code here.
    let _ = sound.render(out, channels as usize);
}

/// The device stopped taking sound. Any thread; touches only atomics.
///
/// # Safety
///
/// `user` points to a live [`Link`].
pub(super) unsafe extern "C" fn gone(user: *mut c_void) {
    // SAFETY: the caller's promise. The sound cell is not touched.
    let link = unsafe { &*user.cast::<Link>() };
    if !link.stopping.load(Ordering::Acquire) {
        link.shared.report_device_lost();
    }
}

/// A started device. Dropping it stops the device.
pub struct Running {
    card: Option<Card>,
    /// Owned: made by `Box::into_raw`, freed on drop, after the card.
    link: NonNull<Link>,
}

// SAFETY: `Link` is reached from here only once the card, and with it the device thread, is gone, apart from the
// atomic `stopping`. Everything in it (the sound side, an `Arc`, atomics) may move between threads.
unsafe impl Send for Running {}

impl Running {
    /// Gives `sound` back on failure.
    pub fn start(
        backend: Backend,
        config: &sh_device_config,
        sound: Box<SoundSide>,
    ) -> Result<Self, (Box<SoundSide>, DeviceError)> {
        let found = Card::new(backend).and_then(|card| {
            let index = card.find(&config.name)?;
            Ok((card, index))
        });
        let (card, index) = match found {
            Ok(found) => found,
            Err(error) => return Err((sound, error)),
        };
        let link = NonNull::from(Box::leak(Box::new(Link::new(sound))));
        let mut running = Self {
            card: Some(card),
            link,
        };
        let started = match running.card.as_mut() {
            // SAFETY: `link` outlives the card (see `Drop`), and miniaudio calls `fill` from one thread at a time.
            Some(card) => unsafe { card.start(index, config, fill, gone, link.as_ptr().cast()) },
            None => Ok(()),
        };
        match started {
            Ok(()) => Ok(running),
            Err(error) => match running.stop() {
                Some(sound) => Err((sound, error)),
                // Cannot happen: nothing else takes the sound side out of the link.
                None => std::process::abort(),
            },
        }
    }

    /// Closes the card. Returns only when no callback is running or will run.
    fn close(&mut self) {
        // SAFETY: `link` is live until drop.
        unsafe { self.link.as_ref() }
            .stopping
            .store(true, Ordering::Release);
        self.card = None;
    }

    /// The float control register the device's first callback ran with; 0 before it.
    pub fn float_control(&self) -> u32 {
        // SAFETY: `link` is live until drop, and this reads an atomic.
        unsafe { self.link.as_ref() }.float_control()
    }

    /// Stops the device, waits for its thread, and returns the sound side.
    pub fn stop(mut self) -> Option<Box<SoundSide>> {
        self.close();
        // SAFETY: the card is gone, so no callback can reach the cell.
        unsafe { &mut *self.link.as_ref().sound.get() }.take()
    }
}

impl Drop for Running {
    fn drop(&mut self) {
        self.close();
        // SAFETY: from `Box::leak` in `start`, freed once, and the card that knew the pointer is gone.
        drop(unsafe { Box::from_raw(self.link.as_ptr()) });
    }
}
