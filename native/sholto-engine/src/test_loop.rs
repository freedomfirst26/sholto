//! For tests only: the sound side on a plain Rust thread at the block's pace, with no sound card. A thread started by
//! .NET waits for the garbage collector after every call into the library, so the soak needs one that .NET cannot stop.

use std::sync::Arc;
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Mutex, PoisonError};
use std::thread::JoinHandle;

use crate::abi::now_ticks;
use crate::device::{DenormalsOff, sleep_until};
use crate::sound::SoundSide;

/// A running loop. Dropping it stops the thread.
pub struct TestLoop {
    stop: Arc<AtomicBool>,
    thread: Option<JoinHandle<Option<Box<SoundSide>>>>,
}

impl TestLoop {
    /// Takes the sound side and renders `frames` frames of `channels` channels once every `frames / sample_rate`
    /// seconds. Gives `sound` back if no thread could be started. The caller has checked that none of the three
    /// numbers is 0.
    pub fn start(
        mut sound: Box<SoundSide>,
        frames: u32,
        channels: u32,
        sample_rate: u32,
    ) -> Result<Self, (Box<SoundSide>, String)> {
        // Restarts the timing; 0 is not a device thread, so the host raises no thread's priority.
        sound.set_audio_thread_id(0);
        let mut out = vec![0.0f32; frames as usize * channels as usize];
        let stop = Arc::new(AtomicBool::new(false));
        // Shared so that a failed spawn, which drops the closure, does not drop the sound side.
        let slot = Arc::new(Mutex::new(Some(sound)));
        let (asked, theirs) = (Arc::clone(&stop), Arc::clone(&slot));
        let spawned = std::thread::Builder::new()
            .name("sholto-test-loop".to_string())
            .spawn(move || {
                let mut sound = take(&theirs)?;
                run(
                    &mut sound,
                    &mut out,
                    channels as usize,
                    frames,
                    sample_rate,
                    &asked,
                );
                Some(sound)
            });
        match spawned {
            Ok(thread) => Ok(Self {
                stop,
                thread: Some(thread),
            }),
            Err(error) => match take(&slot) {
                Some(sound) => Err((sound, format!("no thread for the test loop: {error}"))),
                // Cannot happen: only the thread that did not start would have taken it.
                None => std::process::abort(),
            },
        }
    }

    /// Stops the thread, waits for it and returns the sound side; `None` if the thread died with it.
    pub fn stop(mut self) -> Option<Box<SoundSide>> {
        self.join()
    }

    fn join(&mut self) -> Option<Box<SoundSide>> {
        self.stop.store(true, Ordering::Release);
        self.thread.take()?.join().ok().flatten()
    }
}

impl Drop for TestLoop {
    fn drop(&mut self) {
        drop(self.join());
    }
}

fn take(slot: &Mutex<Option<Box<SoundSide>>>) -> Option<Box<SoundSide>> {
    slot.lock().unwrap_or_else(PoisonError::into_inner).take()
}

/// The loop itself. It does not allocate.
fn run(
    sound: &mut SoundSide,
    out: &mut [f32],
    channels: usize,
    frames: u32,
    sample_rate: u32,
    stop: &AtomicBool,
) {
    let rate = u128::from(sample_rate);
    // Deadlines are counted from `base`, so that rounding a period to whole nanoseconds does not add up.
    let span = |blocks: u64| {
        let nanos = u128::from(blocks) * u128::from(frames) * 1_000_000_000 / rate;
        nanos as u64
    };
    let period = span(1);
    let mut base = now_ticks();
    let mut blocks = 0;
    while !stop.load(Ordering::Acquire) {
        {
            let _denormals = DenormalsOff::new();
            // A fault is published in the state block and as an event; the loop goes on, giving silence.
            let _ = sound.render(out, channels);
        }
        blocks += 1;
        let deadline = base + span(blocks);
        let now = now_ticks();
        if now > deadline + period {
            base = now;
            blocks = 0;
        } else {
            sleep_until(deadline);
        }
    }
}
