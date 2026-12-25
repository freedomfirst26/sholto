//! What leaves the sound thread through rings: rare events, and the recording tap. No locks and no heap on the sound
//! side.

use rtrb::{Consumer, Producer, RingBuffer};

use crate::abi::{
    BorrowedSamples, SH_EV_BUFFER_RELEASED, SH_EV_END_OF_TRACK, SH_EV_ORDER_DROPPED,
    SH_MAX_BORROWED_BUFFERS, sh_event,
};

/// Events the ring holds. It must exceed [`SH_MAX_BORROWED_BUFFERS`].
pub const EVENT_CAPACITY: usize = 1024;

const _: () = assert!(EVENT_CAPACITY > SH_MAX_BORROWED_BUFFERS as usize);

/// The sound side's end.
///
/// A release is never lost. The host lends at most `SH_MAX_BORROWED_BUFFERS` buffers until it has *read* their
/// releases, and every other event is pushed only while more than that many slots are free; so there is always a slot
/// for each buffer still out.
pub struct EventSender {
    producer: Producer<sh_event>,
}

impl EventSender {
    /// Hands the buffer back to the host. Taking it by value is what guarantees nothing reads it afterwards: every
    /// slice of it borrows the [`BorrowedSamples`] that is consumed here.
    pub fn release(&mut self, deck: u32, buffer: BorrowedSamples) {
        let event = sh_event {
            kind: SH_EV_BUFFER_RELEASED,
            deck,
            a: buffer.id(),
            b: 0,
        };
        // Cannot fail within the rule above. If it ever did, the host would keep the buffer pinned until destroy,
        // which leaks and is otherwise harmless.
        let _ = self.producer.push(event);
    }

    /// False if the host has stopped reading and the event was dropped.
    pub fn end_of_track(&mut self, deck: u32) -> bool {
        self.notice(sh_event {
            kind: SH_EV_END_OF_TRACK,
            deck,
            a: 0,
            b: 0,
        })
    }

    /// An order the sound side could not apply. `a` is its sequence number.
    pub fn order_dropped(&mut self, deck: u32, seq: u64) -> bool {
        self.notice(sh_event {
            kind: SH_EV_ORDER_DROPPED,
            deck,
            a: seq,
            b: 0,
        })
    }

    fn notice(&mut self, event: sh_event) -> bool {
        self.producer.slots() > SH_MAX_BORROWED_BUFFERS as usize
            && self.producer.push(event).is_ok()
    }
}

/// The host's end.
pub struct EventReader {
    consumer: Consumer<sh_event>,
}

impl EventReader {
    pub fn pop(&mut self) -> Option<sh_event> {
        self.consumer.pop().ok()
    }
}

/// A new event ring. Not for the sound thread.
pub fn event_channel() -> (EventSender, EventReader) {
    let (producer, consumer) = RingBuffer::new(EVENT_CAPACITY);
    (EventSender { producer }, EventReader { consumer })
}

/// The sound side of the recording tap (`Recording/MixRecorder.cs` and `StereoSampleRing.cs`).
pub struct TapWriter {
    producer: Producer<f32>,
    armed: bool,
    captured_frames: u64,
    dropped_frames: u64,
}

impl TapWriter {
    /// Arming starts both counts again.
    pub fn set_armed(&mut self, on: bool) {
        if on {
            self.captured_frames = 0;
            self.dropped_frames = 0;
        }
        self.armed = on;
    }

    /// Copies channels 1 and 2 of a finished device buffer. All of it or, when there is no room, none of it.
    pub fn write(&mut self, interleaved: &[f32], channels: usize) {
        if !self.armed || channels == 0 {
            return;
        }
        let frames = interleaved.len() / channels;
        let chunk = if channels >= 2 {
            self.producer.write_chunk_uninit(frames * 2).ok()
        } else {
            None
        };
        match chunk {
            Some(chunk) => {
                let stereo = interleaved
                    .chunks_exact(channels)
                    .flat_map(|frame| frame.iter().take(2).copied());
                chunk.fill_from_iter(stereo);
                self.captured_frames += frames as u64;
            }
            None => self.dropped_frames += frames as u64,
        }
    }

    pub fn captured_frames(&self) -> u64 {
        self.captured_frames
    }

    pub fn dropped_frames(&self) -> u64 {
        self.dropped_frames
    }
}

/// The host's end of the tap.
pub struct TapReader {
    consumer: Consumer<f32>,
}

impl TapReader {
    /// Whole stereo frames waiting.
    pub fn available_frames(&self) -> usize {
        self.consumer.slots() / 2
    }

    /// Hands the next `min(frames, available)` frames to `sink` sample by sample, and returns the frame count.
    pub fn read(&mut self, frames: usize, mut sink: impl FnMut(usize, f32)) -> usize {
        let frames = frames.min(self.available_frames());
        let Ok(chunk) = self.consumer.read_chunk(frames * 2) else {
            return 0;
        };
        for (index, sample) in chunk.into_iter().enumerate() {
            sink(index, sample);
        }
        frames
    }

    /// Throws away what is waiting.
    pub fn clear(&mut self) {
        let frames = self.available_frames();
        self.read(frames, |_, _| {});
    }
}

/// A new tap ring of `frames` stereo frames. Not for the sound thread.
pub fn tap_channel(frames: usize) -> (TapWriter, TapReader) {
    let (producer, consumer) = RingBuffer::new(frames * 2);
    (
        TapWriter {
            producer,
            armed: false,
            captured_frames: 0,
            dropped_frames: 0,
        },
        TapReader { consumer },
    )
}
