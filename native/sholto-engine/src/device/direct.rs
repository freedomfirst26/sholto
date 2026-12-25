//! For tests: the callbacks called by hand, with no device, so that the allocation check, which is per thread, can
//! watch them.

use std::ffi::c_void;

use crate::device::running::{Link, fill, gone};
use crate::sound::SoundSide;

pub struct DirectCallback {
    link: Box<Link>,
}

impl DirectCallback {
    pub fn new(sound: Box<SoundSide>) -> Self {
        Self {
            link: Box::new(Link::new(sound)),
        }
    }

    fn user(&mut self) -> *mut c_void {
        std::ptr::from_mut::<Link>(&mut self.link).cast()
    }

    /// One data callback for `out.len() / channels` frames.
    pub fn fill(&mut self, out: &mut [f32], channels: u32) {
        if channels == 0 {
            return;
        }
        let frames = (out.len() / channels as usize) as u32;
        // SAFETY: a live link that `&mut self` makes the only call, and `out` holds `frames * channels` floats.
        unsafe { fill(self.user(), out.as_mut_ptr(), frames, channels) };
    }

    /// What the device calls when it stops taking sound.
    pub fn gone(&mut self) {
        // SAFETY: a live link.
        unsafe { gone(self.user()) };
    }
}
