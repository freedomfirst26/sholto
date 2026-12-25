//! Orders into the sound thread: one writer (the host, under its lock), one reader (the sound thread), no locks in the
//! ring itself. Nothing here owns heap memory, so the sound thread may drop an order it has applied.

use rtrb::{Consumer, Producer, RingBuffer};
use sholto_dsp::bus::mix::HeadphoneMix;
use sholto_dsp::fx::{EffectKind, EffectSettings};
use sholto_dsp::source::{LoopBounds, STEM_COUNT};

use crate::abi::BorrowedSamples;

/// Orders the ring holds.
pub const ORDER_CAPACITY: usize = 4096;

/// The most orders one exported call may queue (a reset or a tempo change reaches every effect).
pub const MAX_BATCH: usize = 32;

/// One order with its place in the sequence.
#[derive(Debug)]
pub struct Order {
    /// Counts from 1 over the whole engine. Orders queued by one exported call share a number.
    pub seq: u64,
    /// Spare, always 0 in version 1: the frame to apply at.
    pub at_frame: u64,
    pub kind: OrderKind,
}

/// What an order asks for. `deck` is already checked against the deck count.
#[derive(Debug)]
pub enum OrderKind {
    /// Does nothing but carry its sequence number to the deck (or the bus, with `None`).
    Nothing {
        deck: Option<u32>,
    },
    LoadTrack {
        deck: u32,
        track: BorrowedSamples,
    },
    SwitchToStems {
        deck: u32,
        stems: [BorrowedSamples; STEM_COUNT],
        now: bool,
    },
    Unload {
        deck: u32,
    },
    Play {
        deck: u32,
        playing: bool,
    },
    Seek {
        deck: u32,
        sample: u64,
    },
    Speed {
        deck: u32,
        speed: f32,
    },
    /// The tempo fader's speed, which the beat gate follows: a scratch moves only `Speed`.
    TempoSpeed {
        deck: u32,
        speed: f32,
    },
    KeyLock {
        deck: u32,
        on: bool,
    },
    Loop {
        deck: u32,
        bounds: Option<LoopBounds>,
    },
    StemGain {
        deck: u32,
        stem: u32,
        gain: f32,
    },
    MasterGain {
        deck: u32,
        gain: f32,
    },
    Cue {
        deck: u32,
        on: bool,
    },
    /// As asked; the control side turns it into the three effect orders below.
    EffectParam {
        deck: u32,
        effect: EffectKind,
        param: u32,
        value: f64,
    },
    /// As asked.
    EffectTempo {
        deck: u32,
        bpm: f64,
    },
    /// As asked. `anchor_sec` is `None` when the track has no grid.
    Grid {
        deck: u32,
        anchor_sec: Option<f64>,
        beat_period_sec: f64,
    },
    /// As asked. `None` is every effect.
    EffectReset {
        deck: u32,
        effect: Option<EffectKind>,
    },
    /// Worked out on the caller's thread: hand to the effect's `set`.
    EffectSettings {
        deck: u32,
        settings: EffectSettings,
    },
    /// For the output stage's `set_mix`.
    EffectMix {
        deck: u32,
        effect: EffectKind,
        mix: f64,
    },
    /// For the output stage's `request_reset`.
    EffectClear {
        deck: u32,
        effect: EffectKind,
    },
    MasterCue {
        on: bool,
    },
    /// `None`: the MIX knob has not been turned.
    HeadphoneMix {
        mix: Option<HeadphoneMix>,
    },
    TapArm {
        on: bool,
    },
}

impl OrderKind {
    /// The deck the order is for; `None` for the buses.
    pub fn deck(&self) -> Option<u32> {
        match self {
            Self::Nothing { deck } => *deck,
            Self::LoadTrack { deck, .. }
            | Self::SwitchToStems { deck, .. }
            | Self::Unload { deck }
            | Self::Play { deck, .. }
            | Self::Seek { deck, .. }
            | Self::Speed { deck, .. }
            | Self::TempoSpeed { deck, .. }
            | Self::KeyLock { deck, .. }
            | Self::Loop { deck, .. }
            | Self::StemGain { deck, .. }
            | Self::MasterGain { deck, .. }
            | Self::Cue { deck, .. }
            | Self::EffectParam { deck, .. }
            | Self::EffectTempo { deck, .. }
            | Self::Grid { deck, .. }
            | Self::EffectReset { deck, .. }
            | Self::EffectSettings { deck, .. }
            | Self::EffectMix { deck, .. }
            | Self::EffectClear { deck, .. } => Some(*deck),
            Self::MasterCue { .. } | Self::HeadphoneMix { .. } | Self::TapArm { .. } => None,
        }
    }

    /// Whether the control side may turn this one order into several.
    pub fn may_expand(&self) -> bool {
        matches!(
            self,
            Self::EffectParam { .. }
                | Self::EffectTempo { .. }
                | Self::Grid { .. }
                | Self::EffectReset { .. }
        )
    }
}

/// The orders of one exported call, gathered without allocating and queued all at once.
#[derive(Debug)]
pub struct Batch {
    items: [Option<OrderKind>; MAX_BATCH],
    len: usize,
}

impl Default for Batch {
    fn default() -> Self {
        Self::new()
    }
}

impl Batch {
    pub fn new() -> Self {
        Self {
            items: std::array::from_fn(|_| None),
            len: 0,
        }
    }

    /// False when the batch is already full; the order is dropped.
    pub fn push(&mut self, kind: OrderKind) -> bool {
        match self.items.get_mut(self.len) {
            Some(slot) => {
                *slot = Some(kind);
                self.len += 1;
                true
            }
            None => false,
        }
    }

    pub fn len(&self) -> usize {
        self.len
    }

    pub fn is_empty(&self) -> bool {
        self.len == 0
    }
}

/// The ring had no room; nothing was queued and no sequence number was used.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct QueueFull;

/// The host's end. It takes `&mut self`, so there is one writer at a time.
pub struct OrderWriter {
    producer: Producer<Order>,
    next_seq: u64,
}

impl OrderWriter {
    /// Room can only grow while the caller holds the writer, so a check here still holds at the push.
    pub fn has_room(&self, orders: usize) -> bool {
        self.producer.slots() >= orders
    }

    /// Queues the whole batch under one sequence number, or none of it. The reader sees it all at once. An empty
    /// batch queues [`OrderKind::Nothing`] for `deck`, so that every number handed out is applied.
    pub fn push_batch(&mut self, mut batch: Batch, deck: Option<u32>) -> Result<u64, QueueFull> {
        if batch.is_empty() {
            batch.push(OrderKind::Nothing { deck });
        }
        let chunk = self
            .producer
            .write_chunk_uninit(batch.len())
            .map_err(|_| QueueFull)?;
        let seq = self.next_seq;
        chunk.fill_from_iter(batch.items.into_iter().flatten().map(|kind| Order {
            seq,
            at_frame: 0,
            kind,
        }));
        self.next_seq += 1;
        Ok(seq)
    }

    pub fn push(&mut self, kind: OrderKind) -> Result<u64, QueueFull> {
        let deck = kind.deck();
        let mut batch = Batch::new();
        batch.push(kind);
        self.push_batch(batch, deck)
    }
}

/// The sound thread's end.
pub struct OrderReader {
    consumer: Consumer<Order>,
}

impl OrderReader {
    /// Orders waiting now. Read it once at the top of a buffer and pop that many, so that a host sending without
    /// pause cannot keep the sound thread here.
    pub fn available(&self) -> usize {
        self.consumer.slots()
    }

    pub fn pop(&mut self) -> Option<Order> {
        self.consumer.pop().ok()
    }
}

/// A new ring. Not for the sound thread.
pub fn channel(capacity: usize) -> (OrderWriter, OrderReader) {
    let (producer, consumer) = RingBuffer::new(capacity);
    (
        OrderWriter {
            producer,
            next_seq: 1,
        },
        OrderReader { consumer },
    )
}
