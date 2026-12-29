//! `Timing/CallbackTimingHistogram.cs` and `CallbackTimingRecorder.cs`. A histogram is written by the sound thread and
//! read by any other, so its counts are atomics.
//!
//! Bucket `i` holds values from `i` to `i + 1` bucket widths. The percentiles stay with whoever reads the counts.

use core::sync::atomic::{AtomicU64, Ordering};

use crate::SetupError;

pub struct TimingHistogram<S> {
    buckets_per_ms: f64,
    range_ms: f64,
    bucket_count: usize,
    /// `bucket_count` buckets and one for everything past the range.
    buckets: S,
    misses: AtomicU64,
    /// An `f64`'s bits.
    max_ms: AtomicU64,
}

impl<S: AsRef<[AtomicU64]>> TimingHistogram<S> {
    pub fn buckets_len(bucket_count: usize) -> usize {
        bucket_count + 1
    }

    /// The buckets handed in start at zero.
    pub fn new(bucket_width_ms: f64, bucket_count: usize, buckets: S) -> Result<Self, SetupError> {
        // C#'s check orders a not-a-number below zero, so it is refused too.
        if bucket_width_ms.is_nan() || bucket_width_ms <= 0.0 || bucket_count < 1 {
            return Err(SetupError::BadParameter);
        }
        if buckets.as_ref().len() < Self::buckets_len(bucket_count) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self {
            buckets_per_ms: 1.0 / bucket_width_ms,
            range_ms: bucket_width_ms * bucket_count as f64,
            bucket_count,
            buckets,
            misses: AtomicU64::new(0),
            max_ms: AtomicU64::new(0),
        })
    }

    /// Counts one value, and counts it as a miss when `miss` is set. Sound thread only (the one writer).
    pub fn record(&self, value_ms: f64, miss: bool) {
        // A value that is not a number fails both comparisons and lands in the first bucket.
        let index = if value_ms >= self.range_ms {
            self.bucket_count
        } else if value_ms > 0.0 {
            (value_ms * self.buckets_per_ms) as usize
        } else {
            0
        };
        if let Some(bucket) = self.buckets.as_ref().get(index) {
            bucket.fetch_add(1, Ordering::SeqCst);
        }
        if miss {
            self.misses.fetch_add(1, Ordering::SeqCst);
        }
        if value_ms > self.max_ms() {
            self.max_ms.store(value_ms.to_bits(), Ordering::Release);
        }
    }

    /// Copies the `bucket_count + 1` counts into `out`, as many as fit, and returns how many.
    pub fn copy_into(&self, out: &mut [u64]) -> usize {
        let counts = self.buckets.as_ref().iter().take(self.bucket_count + 1);
        let mut copied = 0;
        for (into, count) in out.iter_mut().zip(counts) {
            *into = count.load(Ordering::SeqCst);
            copied += 1;
        }
        copied
    }

    pub fn misses(&self) -> u64 {
        self.misses.load(Ordering::SeqCst)
    }

    pub fn max_ms(&self) -> f64 {
        f64::from_bits(self.max_ms.load(Ordering::Acquire))
    }
}

/// The sound thread's own state. The two histograms are passed in, so another thread can read them meanwhile.
#[derive(Debug)]
pub struct TimingRecorder {
    ms_per_tick: f64,
    ms_per_frame: f64,
    late_gap_multiple: f64,
    last_arrival: Option<u64>,
    deadline_ms: f64,
}

impl TimingRecorder {
    pub fn new(sample_rate: u32, ticks_per_second: u64, late_gap_multiple: f64) -> Self {
        Self {
            ms_per_tick: 1000.0 / ticks_per_second as f64,
            ms_per_frame: if sample_rate > 0 {
                1000.0 / f64::from(sample_rate)
            } else {
                0.0
            },
            late_gap_multiple,
            last_arrival: None,
            deadline_ms: 0.0,
        }
    }

    /// A callback started: records the gap since the last one.
    pub fn arrived<S: AsRef<[AtomicU64]>>(
        &mut self,
        gaps: &TimingHistogram<S>,
        now_ticks: u64,
        frames: usize,
    ) {
        // A buffer of no frames still moves the last arrival on.
        let Some(last) = self.last_arrival.replace(now_ticks) else {
            return;
        };
        if frames == 0 || self.ms_per_frame <= 0.0 {
            return;
        }
        let gap_ms = ticks_between(last, now_ticks) * self.ms_per_tick;
        let late = gap_ms > frames as f64 * self.ms_per_frame * self.late_gap_multiple;
        gaps.record(gap_ms, late);
    }

    /// A callback ended: records how long it took.
    pub fn finished<S: AsRef<[AtomicU64]>>(
        &mut self,
        durations: &TimingHistogram<S>,
        started_ticks: u64,
        finished_ticks: u64,
        frames: usize,
    ) {
        let elapsed_ms = ticks_between(started_ticks, finished_ticks) * self.ms_per_tick;
        let deadline_ms = frames as f64 * self.ms_per_frame;
        durations.record(elapsed_ms, deadline_ms > 0.0 && elapsed_ms > deadline_ms);
        if deadline_ms > 0.0 {
            self.deadline_ms = deadline_ms;
        }
    }

    /// The last buffer's length in microseconds.
    pub fn deadline_micros(&self) -> u64 {
        (self.deadline_ms * 1000.0) as u64
    }
}

/// `later - earlier`, signed as C#'s `long` ticks are.
fn ticks_between(earlier: u64, later: u64) -> f64 {
    later.wrapping_sub(earlier) as i64 as f64
}
