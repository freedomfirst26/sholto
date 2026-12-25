//! Twin of `StemMixLoopRegionTests.cs`. A loop's two ends travel to the sound thread in one order, so the hand-over to
//! test is the order ring.

use std::sync::atomic::{AtomicBool, Ordering};

use sholto_dsp::source::LoopBounds;
use sholto_engine::queue::{self, OrderKind};

#[test]
fn a_reader_never_sees_a_loop_start_paired_with_another_regions_end() {
    const SHIFTS: u64 = 1_000_000;
    const LENGTH: u64 = 1_000;
    let (mut writer, mut reader) = queue::channel(64);
    let done = AtomicBool::new(false);
    let (reads, torn) = std::thread::scope(|scope| {
        let consumer = scope.spawn(|| {
            let (mut reads, mut torn) = (0_u64, 0_u64);
            loop {
                let finished = done.load(Ordering::Acquire);
                match reader.pop().map(|order| order.kind) {
                    Some(OrderKind::Loop {
                        bounds: Some(bounds),
                        ..
                    }) => {
                        reads += 1;
                        torn += u64::from(bounds.end - bounds.start != LENGTH);
                    }
                    Some(_) => {}
                    None if finished => break,
                    None => std::thread::yield_now(),
                }
            }
            (reads, torn)
        });
        let mut start = 2;
        while start < 2 * SHIFTS && !consumer.is_finished() {
            let bounds = Some(LoopBounds {
                start,
                end: start + LENGTH,
            });
            if writer.push(OrderKind::Loop { deck: 0, bounds }).is_ok() {
                start += 2;
            } else {
                std::thread::yield_now();
            }
        }
        done.store(true, Ordering::Release);
        consumer.join().expect("the reader")
    });
    assert!(reads > 0, "the reader never saw a loop");
    assert_eq!(torn, 0);
}
