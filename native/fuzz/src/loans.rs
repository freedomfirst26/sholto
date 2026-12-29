//! The late-read check, on the host's side only: the engine is not changed for it.
//!
//! Every loan gets memory of its own. The moment the release event for a loan is polled (or the call that would have
//! lent it is refused) the memory is filled with a poison and kept, so that an engine that reads it afterwards puts the
//! poison into its output. With NaN as the poison the output stops being finite; comparing a run poisoned with NaN
//! with one poisoned with another value finds a late read even where the orders themselves produce NaN.

#![allow(dead_code)]

use std::collections::BTreeMap;

use sholto_engine::abi::sh_buffer;

/// Memory the engine may be holding a pointer to. It is reached only through raw pointers, and freed only on drop.
struct Allocation(*mut [f32]);

impl Allocation {
    fn new(samples: Vec<f32>) -> Self {
        Self(Box::into_raw(samples.into_boxed_slice()))
    }

    fn samples(&self) -> *const f32 {
        self.0.cast::<f32>()
    }

    fn fill(&self, value: f32) {
        let first = self.0.cast::<f32>();
        for index in 0..self.0.len() {
            // SAFETY: `index` is inside the allocation, and the caller's rule is that nobody borrows it any more.
            unsafe { first.add(index).write(value) };
        }
    }
}

impl Drop for Allocation {
    fn drop(&mut self) {
        // SAFETY: from `Box::into_raw` in `new`, freed once. The owner destroys the engine first.
        drop(unsafe { Box::from_raw(self.0) });
    }
}

/// The buffers of one engine. Drop it only after the engine is destroyed.
pub struct Loans {
    poison: f32,
    next_id: u64,
    out: BTreeMap<u64, Allocation>,
    /// Given back or never taken: poisoned, and kept so that the address is not used again.
    poisoned: Vec<Allocation>,
    /// Made but not yet settled by [`Loans::lent`] or [`Loans::refused`].
    offered: BTreeMap<u64, Allocation>,
}

impl Loans {
    pub fn new(poison: f32) -> Self {
        Self {
            poison,
            next_id: 1,
            out: BTreeMap::new(),
            poisoned: Vec::new(),
            offered: BTreeMap::new(),
        }
    }

    pub fn outstanding(&self) -> usize {
        self.out.len()
    }

    /// The smallest id out, to try to lend again.
    pub fn an_id_still_out(&self) -> Option<u64> {
        self.out.keys().next().copied()
    }

    /// A buffer over these samples under a fresh id, to be settled by the call's result.
    pub fn offer(&mut self, samples: Vec<f32>) -> sh_buffer {
        let id = self.next_id;
        self.next_id += 1;
        let sample_count = samples.len() as u64;
        let memory = Allocation::new(samples);
        let buffer = sh_buffer {
            id,
            samples: memory.samples(),
            sample_count,
        };
        self.offered.insert(id, memory);
        buffer
    }

    /// The call took the buffer.
    pub fn lent(&mut self, id: u64) {
        if let Some(memory) = self.offered.remove(&id) {
            assert!(
                self.out.insert(id, memory).is_none(),
                "the engine accepted id {id} while it was still out"
            );
        }
    }

    /// The call refused the buffer, so nothing may be kept of it.
    pub fn refused(&mut self, id: u64) {
        if let Some(memory) = self.offered.remove(&id) {
            memory.fill(self.poison);
            self.poisoned.push(memory);
        }
    }

    /// The release event of `id` has been polled.
    pub fn released(&mut self, id: u64) {
        let Some(memory) = self.out.remove(&id) else {
            panic!("release of id {id}, which is not out");
        };
        memory.fill(self.poison);
        self.poisoned.push(memory);
    }
}
