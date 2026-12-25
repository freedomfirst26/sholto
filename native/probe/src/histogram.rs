//! Gaps between callbacks, counted into fixed 0.25 ms buckets. Recording takes no lock and allocates nothing.

use std::sync::atomic::{AtomicU64, Ordering};

pub const BUCKET_NS: u64 = 250_000;
/// 4000 buckets cover one second; longer gaps share one overflow bucket (the exact longest is kept apart).
pub const BUCKETS: usize = 4000;

pub struct Histogram {
    buckets: [AtomicU64; BUCKETS + 1],
    late: AtomicU64,
    max_ns: AtomicU64,
}

/// Bucket `i` holds gaps from `i * 0.25` ms up to, but not including, `(i + 1) * 0.25` ms.
pub fn bucket_of(gap_ns: u64) -> usize {
    usize::try_from(gap_ns / BUCKET_NS).map_or(BUCKETS, |i| i.min(BUCKETS))
}

impl Histogram {
    pub fn new() -> Self {
        Self {
            buckets: std::array::from_fn(|_| AtomicU64::new(0)),
            late: AtomicU64::new(0),
            max_ns: AtomicU64::new(0),
        }
    }

    /// Counts one gap; it is late when it is longer than `late_over_ns`.
    pub fn record(&self, gap_ns: u64, late_over_ns: u64) {
        if let Some(bucket) = self.buckets.get(bucket_of(gap_ns)) {
            bucket.fetch_add(1, Ordering::Relaxed);
        }
        if gap_ns > late_over_ns {
            self.late.fetch_add(1, Ordering::Relaxed);
        }
        self.max_ns.fetch_max(gap_ns, Ordering::Relaxed);
    }

    pub fn count(&self) -> u64 {
        self.buckets.iter().map(|b| b.load(Ordering::Relaxed)).sum()
    }

    pub fn late(&self) -> u64 {
        self.late.load(Ordering::Relaxed)
    }

    pub fn max_ns(&self) -> u64 {
        self.max_ns.load(Ordering::Relaxed)
    }

    /// The gap that `percent` of all gaps do not exceed, rounded up to its bucket's upper edge and never above the
    /// longest gap seen. 0 when nothing was recorded.
    pub fn percentile_ns(&self, percent: u32) -> u64 {
        let count = self.count();
        if count == 0 {
            return 0;
        }
        let rank = (count * u64::from(percent.min(100))).div_ceil(100).max(1);
        let mut seen = 0;
        for (i, bucket) in self.buckets.iter().enumerate().take(BUCKETS) {
            seen += bucket.load(Ordering::Relaxed);
            if seen >= rank {
                return ((i as u64 + 1) * BUCKET_NS).min(self.max_ns());
            }
        }
        self.max_ns()
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const MS: u64 = 1_000_000;

    #[test]
    fn bucket_edges() {
        assert_eq!(bucket_of(0), 0);
        assert_eq!(bucket_of(BUCKET_NS - 1), 0);
        assert_eq!(bucket_of(BUCKET_NS), 1);
        assert_eq!(bucket_of(5 * MS), 20);
        assert_eq!(bucket_of(1000 * MS - 1), BUCKETS - 1);
        assert_eq!(bucket_of(1000 * MS), BUCKETS);
        assert_eq!(bucket_of(u64::MAX), BUCKETS);
    }

    #[test]
    fn empty_histogram_reads_zero() {
        let h = Histogram::new();
        assert_eq!(
            (h.count(), h.late(), h.max_ns(), h.percentile_ns(99)),
            (0, 0, 0, 0)
        );
    }

    #[test]
    fn late_means_strictly_over_the_limit() {
        let h = Histogram::new();
        h.record(15 * MS, 15 * MS);
        h.record(15 * MS + 1, 15 * MS);
        assert_eq!(h.late(), 1);
        assert_eq!(h.max_ns(), 15 * MS + 1);
    }

    #[test]
    fn percentiles_use_the_upper_edge_of_the_bucket() {
        let h = Histogram::new();
        for _ in 0..98 {
            h.record(5 * MS, u64::MAX);
        }
        h.record(9 * MS, u64::MAX);
        h.record(40 * MS, u64::MAX);
        assert_eq!(h.percentile_ns(50), 5 * MS + BUCKET_NS);
        assert_eq!(h.percentile_ns(99), 9 * MS + BUCKET_NS);
        assert_eq!(h.percentile_ns(100), 40 * MS);
    }

    #[test]
    fn percentile_never_exceeds_the_longest_gap_and_handles_overflow() {
        let h = Histogram::new();
        h.record(MS / 10, u64::MAX);
        assert_eq!(h.percentile_ns(50), MS / 10);
        let h = Histogram::new();
        h.record(3000 * MS, u64::MAX);
        assert_eq!(h.percentile_ns(50), 3000 * MS);
    }
}
