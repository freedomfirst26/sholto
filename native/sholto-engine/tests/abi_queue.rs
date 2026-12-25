//! The rings: order and numbering, a full queue, releases that cannot be lost, the tap.

use sholto_engine::abi::{
    BorrowedSamples, SH_EV_BUFFER_RELEASED, SH_EV_END_OF_TRACK, SH_MAX_BORROWED_BUFFERS,
};
use sholto_engine::events::{EVENT_CAPACITY, event_channel, tap_channel};
use sholto_engine::queue::{self, Batch, MAX_BATCH, OrderKind, QueueFull};

fn seek(sample: u64) -> OrderKind {
    OrderKind::Seek { deck: 0, sample }
}

#[test]
fn orders_come_out_in_order_with_their_numbers() {
    let (mut writer, mut reader) = queue::channel(16);
    for sample in 0..5 {
        assert_eq!(writer.push(seek(sample)), Ok(sample + 1));
    }
    assert_eq!(reader.available(), 5);
    for sample in 0..5 {
        let order = reader.pop().expect("queued");
        assert_eq!((order.seq, order.at_frame), (sample + 1, 0));
        assert!(matches!(order.kind, OrderKind::Seek { sample: s, .. } if s == sample));
    }
    assert!(reader.pop().is_none());
}

#[test]
fn a_full_queue_refuses_and_keeps_what_it_has() {
    let (mut writer, mut reader) = queue::channel(3);
    for sample in 0..3 {
        writer.push(seek(sample)).expect("room");
    }
    assert!(!writer.has_room(1));
    assert_eq!(writer.push(seek(99)), Err(QueueFull));
    assert_eq!(reader.available(), 3);
    assert_eq!(reader.pop().map(|o| o.seq), Some(1));
    // The refused order used no number.
    assert_eq!(writer.push(seek(3)), Ok(4));
    let left: Vec<u64> = std::iter::from_fn(|| reader.pop()).map(|o| o.seq).collect();
    assert_eq!(left, [2, 3, 4]);
}

#[test]
fn a_batch_shares_one_number_and_goes_in_whole_or_not_at_all() {
    let (mut writer, mut reader) = queue::channel(3);
    let batch = |count: u64| {
        let mut batch = Batch::new();
        (0..count).for_each(|sample| assert!(batch.push(seek(sample))));
        batch
    };
    assert_eq!(writer.push_batch(batch(2), Some(0)), Ok(1));
    assert_eq!(writer.push_batch(batch(2), Some(0)), Err(QueueFull));
    assert_eq!(reader.available(), 2);
    assert_eq!(reader.pop().map(|o| o.seq), Some(1));
    assert_eq!(reader.pop().map(|o| o.seq), Some(1));
}

#[test]
fn an_empty_batch_still_carries_its_number() {
    let (mut writer, mut reader) = queue::channel(2);
    assert_eq!(writer.push_batch(Batch::new(), Some(1)), Ok(1));
    let order = reader.pop().expect("queued");
    assert!(matches!(order.kind, OrderKind::Nothing { deck: Some(1) }));
}

#[test]
fn a_batch_has_a_limit() {
    let mut batch = Batch::new();
    for sample in 0..MAX_BATCH as u64 {
        assert!(batch.push(seek(sample)));
    }
    assert!(!batch.push(seek(0)));
    assert_eq!(batch.len(), MAX_BATCH);
}

#[test]
fn releases_fit_even_after_every_other_event_has_been_refused() {
    let samples = [0.0f32; 2];
    let (mut sender, mut reader) = event_channel();
    let mut ends = 0;
    while sender.end_of_track(0) {
        ends += 1;
    }
    assert_eq!(ends, EVENT_CAPACITY - SH_MAX_BORROWED_BUFFERS as usize);
    for id in 1..=u64::from(SH_MAX_BORROWED_BUFFERS) {
        // SAFETY: `samples` outlives every value made from it here and is never written.
        let buffer = unsafe { BorrowedSamples::from_raw(id, samples.as_ptr(), samples.len()) };
        sender.release(0, buffer);
    }
    let kinds: Vec<u32> = std::iter::from_fn(|| reader.pop())
        .map(|e| e.kind)
        .collect();
    let released = kinds
        .iter()
        .filter(|&&k| k == SH_EV_BUFFER_RELEASED)
        .count();
    assert_eq!(released, SH_MAX_BORROWED_BUFFERS as usize);
    assert_eq!(
        kinds.iter().filter(|&&k| k == SH_EV_END_OF_TRACK).count(),
        ends
    );
}

#[test]
fn the_tap_copies_the_first_two_channels_whole_buffers_only() {
    let (mut writer, mut reader) = tap_channel(3);
    writer.write(&[1.0, 2.0, 3.0, 4.0], 4);
    assert_eq!(reader.available_frames(), 0, "not armed");
    writer.set_armed(true);
    writer.write(&[1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0], 4);
    writer.write(&[9.0, 9.0, 9.0, 9.0], 2);
    assert_eq!((writer.captured_frames(), writer.dropped_frames()), (2, 2));
    let mut got = [0.0; 4];
    assert_eq!(reader.read(8, |i, s| got[i] = s), 2);
    assert_eq!(got, [1.0, 2.0, 5.0, 6.0]);
    writer.write(&[1.0], 1);
    assert_eq!(writer.dropped_frames(), 3, "one channel carries no stereo");
    writer.set_armed(true);
    assert_eq!((writer.captured_frames(), writer.dropped_frames()), (0, 0));
}
