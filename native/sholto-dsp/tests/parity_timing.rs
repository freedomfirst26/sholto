//! `Timing/CallbackTiming{Histogram,Recorder}Tests.cs`. Percentiles and the summary record are worked out in C#.

mod parity_support;

use std::sync::atomic::AtomicU64;

use parity_support::assert_places;
use sholto_dsp::timing::{TimingHistogram, TimingRecorder};

type Histogram = TimingHistogram<Vec<AtomicU64>>;

fn histogram(width: f64, buckets: usize) -> Histogram {
    let memory = (0..Histogram::buckets_len(buckets))
        .map(|_| AtomicU64::new(0))
        .collect();
    TimingHistogram::new(width, buckets, memory).unwrap()
}

fn buckets(h: &Histogram) -> Vec<u64> {
    let mut out = vec![0; 1_000];
    let n = h.copy_into(&mut out);
    out.truncate(n);
    out
}

fn count(h: &Histogram) -> u64 {
    buckets(h).iter().sum()
}

/// Four buckets of 1 ms and one for 4 ms and over.
fn four() -> Histogram {
    histogram(1.0, 4)
}

#[test]
fn a_value_lands_in_the_bucket_whose_range_holds_it() {
    let h = four();
    for value in [0.0, 0.99, 1.0, 2.5, 3.999] {
        h.record(value, false);
    }
    assert_eq!(buckets(&h), [2, 1, 1, 1, 0]);
}

#[test]
fn the_quarter_millisecond_edge_belongs_to_the_next_bucket() {
    let h = histogram(0.25, 200);
    h.record(0.25, false);
    h.record(0.2499, false);
    assert_eq!(buckets(&h)[..2], [1, 1]);
}

#[test]
fn values_at_or_past_the_range_go_to_the_overflow_bucket() {
    let h = four();
    h.record(4.0, false);
    h.record(1000.0, false);
    let out = buckets(&h);
    assert_eq!((out.len(), out[4]), (5, 2));
}

#[test]
fn a_negative_value_counts_in_the_first_bucket() {
    let h = four();
    h.record(-3.0, false);
    assert_eq!(buckets(&h)[0], 1);
}

#[test]
fn only_values_recorded_as_misses_are_counted_as_misses() {
    let h = four();
    h.record(1.0, false);
    h.record(5.0, true);
    h.record(2.0, true);
    assert_eq!((h.misses(), count(&h)), (2, 3));
}

#[test]
fn the_maximum_is_the_largest_value_recorded() {
    let h = four();
    for value in [2.5, 17.25, 3.0] {
        h.record(value, false);
    }
    assert_eq!(h.max_ms(), 17.25);
}

#[test]
fn a_copy_of_the_buckets_is_not_changed_by_later_values() {
    let h = four();
    h.record(0.5, false);
    let before = buckets(&h);
    h.record(0.5, false);
    assert_eq!(before.iter().sum::<u64>(), 1);
    assert_eq!(count(&h), 2);
}

#[test]
fn a_zero_width_or_empty_histogram_is_refused() {
    for (width, size) in [(0.0, 4), (1.0, 0)] {
        let memory = vec![AtomicU64::new(0), AtomicU64::new(0)];
        assert!(
            TimingHistogram::new(width, size, memory).is_err(),
            "{width} {size}"
        );
    }
}

/// 48 kHz and a clock of 1000 ticks a second, so a tick is a millisecond and 960 frames have a 20 ms deadline.
struct Rig {
    recorder: TimingRecorder,
    durations: Histogram,
    gaps: Histogram,
}

const FRAMES: usize = 960;

impl Rig {
    fn new() -> Self {
        Self {
            recorder: TimingRecorder::new(48_000, 1000, 3.0),
            durations: histogram(0.25, 200),
            gaps: histogram(0.25, 400),
        }
    }

    fn finished(&mut self, start: u64, end: u64, frames: usize) {
        self.recorder.finished(&self.durations, start, end, frames);
    }

    fn arrived(&mut self, at: u64) {
        self.recorder.arrived(&self.gaps, at, FRAMES);
    }

    fn deadline_ms(&self) -> f64 {
        self.recorder.deadline_micros() as f64 / 1000.0
    }
}

#[test]
fn a_callback_within_the_buffer_period_is_not_a_miss() {
    let mut rig = Rig::new();
    rig.finished(100, 105, FRAMES);
    assert_eq!((count(&rig.durations), rig.durations.misses()), (1, 0));
    assert_eq!(rig.durations.max_ms(), 5.0);
}

#[test]
fn a_callback_longer_than_the_buffer_period_is_a_miss() {
    let mut rig = Rig::new();
    rig.finished(100, 105, FRAMES);
    rig.finished(200, 221, FRAMES);
    rig.finished(300, 319, FRAMES);
    assert_eq!((count(&rig.durations), rig.durations.misses()), (3, 1));
    assert_eq!(rig.durations.max_ms(), 21.0);
}

#[test]
fn the_deadline_is_the_period_of_the_latest_buffer() {
    let mut rig = Rig::new();
    rig.finished(100, 105, FRAMES);
    rig.finished(200, 205, 480);
    assert_places(10.0, rig.deadline_ms(), 6);
}

#[test]
fn a_callback_that_fills_no_frames_has_no_deadline_to_miss() {
    let mut rig = Rig::new();
    rig.finished(100, 500, 0);
    assert_eq!((count(&rig.durations), rig.durations.misses()), (1, 0));
    assert_eq!(rig.deadline_ms(), 0.0);
}

#[test]
fn the_first_callback_has_no_gap_to_measure() {
    let mut rig = Rig::new();
    rig.arrived(1000);
    assert_eq!(count(&rig.gaps), 0);
}

#[test]
fn a_gap_is_the_time_between_two_callback_starts() {
    let mut rig = Rig::new();
    for at in [1000, 1020, 1041] {
        rig.arrived(at);
    }
    assert_eq!((count(&rig.gaps), rig.gaps.misses()), (2, 0));
    assert_eq!(rig.gaps.max_ms(), 21.0);
}

#[test]
fn a_gap_of_more_than_three_buffers_is_a_late_wake_up() {
    let mut rig = Rig::new();
    for at in [1000, 1059, 1120] {
        rig.arrived(at);
    }
    assert_eq!(rig.gaps.misses(), 1);
    assert_eq!(rig.gaps.max_ms(), 61.0);
}

#[test]
fn a_clock_that_starts_at_zero_still_has_a_first_callback() {
    let mut rig = Rig::new();
    rig.arrived(0);
    rig.arrived(20);
    assert_eq!(count(&rig.gaps), 1);
}
