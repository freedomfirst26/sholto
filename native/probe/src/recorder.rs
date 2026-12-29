//! What the sound thread writes and the main thread reads. Atomics only: no locks, no allocation, no printing.

use std::sync::atomic::{AtomicBool, AtomicI32, AtomicU64, Ordering};
use std::time::Instant;

use crate::histogram::Histogram;

pub struct Recorder {
    epoch: Instant,
    late_over_ns: u64,
    /// Time of the previous callback since `epoch`; 0 before the first.
    last_ns: AtomicU64,
    thread_id: AtomicI32,
    armed: AtomicBool,
    pub gaps: Histogram,
}

impl Recorder {
    pub fn new(late_over_ns: u64) -> Self {
        Self {
            epoch: Instant::now(),
            late_over_ns,
            last_ns: AtomicU64::new(0),
            thread_id: AtomicI32::new(0),
            armed: AtomicBool::new(false),
            gaps: Histogram::new(),
        }
    }

    pub fn now_ns(&self) -> u64 {
        u64::try_from(self.epoch.elapsed().as_nanos()).unwrap_or(u64::MAX)
    }

    /// Called once per callback. Gaps are counted only while armed.
    pub fn on_callback(&self, now_ns: u64) {
        let previous = self.last_ns.swap(now_ns.max(1), Ordering::Relaxed);
        if previous != 0 && self.armed.load(Ordering::Relaxed) {
            self.gaps
                .record(now_ns.saturating_sub(previous), self.late_over_ns);
        }
    }

    pub fn arm(&self) {
        self.armed.store(true, Ordering::Relaxed);
    }

    /// Stops counting. If callbacks had already stopped (a lost device), the silence up to `now_ns` is counted as
    /// one gap, because no later callback would ever record it. Returns whether it did.
    pub fn finish(&self, now_ns: u64) -> bool {
        self.armed.store(false, Ordering::Relaxed);
        let last = self.last_ns.load(Ordering::Relaxed);
        let silent = now_ns.saturating_sub(last);
        let stalled = last != 0 && silent > self.late_over_ns;
        if stalled {
            self.gaps.record(silent, self.late_over_ns);
        }
        stalled
    }

    pub fn thread_id(&self) -> i32 {
        self.thread_id.load(Ordering::Relaxed)
    }

    pub fn needs_thread_id(&self) -> bool {
        self.thread_id() == 0
    }

    pub fn publish_thread_id(&self, id: i32) {
        self.thread_id.store(id, Ordering::Relaxed);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const MS: u64 = 1_000_000;

    #[test]
    fn counts_only_while_armed() {
        let r = Recorder::new(15 * MS);
        r.on_callback(MS);
        r.on_callback(6 * MS);
        assert_eq!(r.gaps.count(), 0);
        r.arm();
        r.on_callback(26 * MS);
        assert_eq!((r.gaps.count(), r.gaps.late()), (1, 1));
        assert!(!r.finish(30 * MS));
        r.on_callback(100 * MS);
        assert_eq!(r.gaps.count(), 1);
    }

    #[test]
    fn a_stall_at_the_end_is_counted() {
        let r = Recorder::new(15 * MS);
        r.arm();
        r.on_callback(MS);
        assert!(r.finish(501 * MS));
        assert_eq!((r.gaps.count(), r.gaps.max_ns()), (1, 500 * MS));
    }
}
