//! The callback timing histogram and recorder.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use std::sync::atomic::AtomicU64;

use sholto_dsp::SetupError;
use sholto_dsp::timing::{TimingHistogram, TimingRecorder};

type Histogram = TimingHistogram<Vec<AtomicU64>>;

const NANOS: u64 = 1_000_000_000;
const MS: u64 = 1_000_000;

fn histogram(width: f64, buckets: usize) -> Histogram {
    let memory = (0..Histogram::buckets_len(buckets))
        .map(|_| AtomicU64::new(0))
        .collect();
    TimingHistogram::new(width, buckets, memory).unwrap()
}

fn counts(histogram: &Histogram) -> Vec<u64> {
    let mut out = vec![0; 1_000];
    let n = histogram.copy_into(&mut out);
    out.truncate(n);
    out
}

#[test]
fn bad_shapes_are_refused() {
    let memory = || vec![AtomicU64::new(0)];
    for (width, buckets) in [(0.0, 1), (-1.0, 1), (f64::NAN, 1), (0.25, 0)] {
        let built = TimingHistogram::new(width, buckets, memory());
        assert_eq!(built.err(), Some(SetupError::BadParameter));
    }
    let short = TimingHistogram::new(0.25, 1, memory());
    assert_eq!(short.err(), Some(SetupError::MemoryTooSmall));
}

#[test]
fn values_land_in_their_buckets() {
    let h = histogram(0.25, 4);
    for value in [0.0, -1.0, f64::NAN, 0.25, 0.99] {
        h.record(value, false);
    }
    assert_eq!(h.max_ms(), 0.99);
    h.record(1.0, true);
    h.record(f64::INFINITY, true);
    assert_eq!(counts(&h), [3, 1, 0, 1, 2]);
    assert_eq!(h.misses(), 2);
    assert_eq!(h.max_ms(), f64::INFINITY);
    let mut two = [0; 2];
    assert_eq!(h.copy_into(&mut two), 2);
    assert_eq!(two, [3, 1]);
}

#[test]
fn the_recorder_counts_late_and_over_deadline_callbacks() {
    let (durations, gaps) = (histogram(0.25, 200), histogram(0.25, 400));
    let mut recorder = TimingRecorder::new(48_000, NANOS, 3.0);
    assert_eq!(recorder.deadline_micros(), 0);
    no_alloc::run(|| {
        // The first arrival has nothing to be late after.
        recorder.arrived(&gaps, 0, 960);
        recorder.finished(&durations, 0, 5 * MS, 960);
        recorder.arrived(&gaps, 40 * MS, 960);
        recorder.finished(&durations, 40 * MS, 65 * MS, 960);
        recorder.arrived(&gaps, 110 * MS, 960);
        // No frames: not recorded as a gap, but the next gap is measured from here.
        recorder.arrived(&gaps, 500 * MS, 0);
        recorder.arrived(&gaps, 510 * MS, 960);
        recorder.finished(&durations, 0, MS, 0);
    });
    assert_eq!(counts(&gaps).iter().sum::<u64>(), 3);
    assert_eq!(gaps.misses(), 1);
    assert!((gaps.max_ms() - 70.0).abs() < 1e-9);
    assert_eq!(counts(&durations).iter().sum::<u64>(), 3);
    assert_eq!(durations.misses(), 1);
    assert_eq!(recorder.deadline_micros(), 20_000);
}

#[test]
fn no_sample_rate_means_no_gaps_and_no_deadline() {
    let (durations, gaps) = (histogram(0.25, 4), histogram(0.25, 4));
    let mut recorder = TimingRecorder::new(0, NANOS, 3.0);
    recorder.arrived(&gaps, 0, 960);
    recorder.arrived(&gaps, 100 * MS, 960);
    recorder.finished(&durations, 0, 100 * MS, 960);
    assert_eq!(counts(&gaps).iter().sum::<u64>(), 0);
    assert_eq!((durations.misses(), recorder.deadline_micros()), (0, 0));
}
