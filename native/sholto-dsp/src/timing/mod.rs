//! `Timing/CallbackTimingHistogram.cs` and `CallbackTimingRecorder.cs`. A histogram is written by the sound thread and
//! read by any other, so its counts are atomics.
#![allow(dead_code)] // Until the unit is ported.

use core::sync::atomic::AtomicU64;

use crate::SetupError;

pub struct TimingHistogram<S> {
    bucket_width_ms: f64,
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
        if bucket_width_ms <= 0.0 || bucket_count < 1 {
            return Err(SetupError::BadParameter);
        }
        if buckets.as_ref().len() < Self::buckets_len(bucket_count) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self {
            bucket_width_ms,
            bucket_count,
            buckets,
            misses: AtomicU64::new(0),
            max_ms: AtomicU64::new(0),
        })
    }

    /// Sound thread.
    pub fn record(&self, value_ms: f64, miss: bool) {
        // To port.
        let _ = (value_ms, miss);
    }

    /// Copies the `bucket_count + 1` counts into `out`, as many as fit, and returns how many.
    pub fn copy_into(&self, out: &mut [u64]) -> usize {
        // To port.
        let _ = out;
        0
    }

    pub fn misses(&self) -> u64 {
        0
    }

    pub fn max_ms(&self) -> f64 {
        0.0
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
        // To port.
        let _ = (gaps, now_ticks, frames);
    }

    /// A callback ended: records how long it took.
    pub fn finished<S: AsRef<[AtomicU64]>>(
        &mut self,
        durations: &TimingHistogram<S>,
        started_ticks: u64,
        finished_ticks: u64,
        frames: usize,
    ) {
        // To port.
        let _ = (durations, started_ticks, finished_ticks, frames);
    }

    /// The last buffer's length in microseconds.
    pub fn deadline_micros(&self) -> u64 {
        (self.deadline_ms * 1000.0) as u64
    }
}
