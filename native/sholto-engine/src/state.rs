//! What the sound thread publishes, read straight from memory.
//!
//! **Who writes, with which ordering.** Every field of the two blocks is written by the sound side only, through the one
//! [`StatePublisher`] (it cannot be cloned). The single exception is `peak_bits`, which the host also writes, by
//! exchanging it with 0.
//!
//! - Data fields are stored with `Release`, and `applied_seq` is stored last, also with `Release`. A reader loads
//!   `applied_seq` first with `Acquire` (C#: `Volatile.Read`): having seen number N, it then reads values at least as
//!   new as the buffer that applied order N.
//! - `stamp_sequence` is a seqlock. The writer stores it odd, issues a `Release` fence, publishes, stores
//!   `stamp_ticks`, then stores it even with `Release`. A reader loads sequence, ticks, the values it wants, then
//!   sequence again, all with `Acquire`, and trusts them only if both sequences are equal and even.
//! - `peak_bits` is raised with a compare-and-swap loop, which only the host's exchange can make retry.
//! - `faulted` is stored with `Release` after the fault text.

use std::mem::{offset_of, size_of};
use std::sync::Arc;
use std::sync::atomic::{AtomicBool, AtomicU8, AtomicU64, AtomicUsize, Ordering, fence};

use sholto_dsp::SetupError;
use sholto_dsp::timing::TimingHistogram;

use crate::abi::{sh_deck_state, sh_engine_state};

/// Bytes of fault text kept.
pub const FAULT_TEXT_CAPACITY: usize = 512;

/// [`sh_deck_state`] as the engine writes it.
#[repr(C)]
#[derive(Debug, Default)]
pub struct AtomicDeckState {
    applied_seq: AtomicU64,
    position_bits: AtomicU64,
    playing: AtomicU64,
    loaded: AtomicU64,
    length_samples: AtomicU64,
    peak_bits: AtomicU64,
    stretched: AtomicU64,
}

/// [`sh_engine_state`] as the engine writes it.
#[repr(C)]
#[derive(Debug, Default)]
pub struct AtomicEngineState {
    stamp_sequence: AtomicU64,
    stamp_ticks: AtomicU64,
    callbacks: AtomicU64,
    over_deadline: AtomicU64,
    late: AtomicU64,
    deadline_micros: AtomicU64,
    audio_thread_id: AtomicU64,
    faulted: AtomicU64,
    orders_dropped: AtomicU64,
    tap_captured_frames: AtomicU64,
    tap_dropped_frames: AtomicU64,
    applied_seq: AtomicU64,
}

/// The host reads the atomic blocks through the plain structs, so the two must have one layout.
macro_rules! same_layout {
    ($plain:ty, $atomic:ty, $($field:ident),+) => {
        const _: () = {
            assert!(size_of::<$plain>() == size_of::<$atomic>());
            assert!(align_of::<$plain>() == align_of::<$atomic>());
            $(assert!(offset_of!($plain, $field) == offset_of!($atomic, $field));)+
        };
    };
}

same_layout!(
    sh_deck_state,
    AtomicDeckState,
    applied_seq,
    position_bits,
    playing,
    loaded,
    length_samples,
    peak_bits,
    stretched
);
same_layout!(
    sh_engine_state,
    AtomicEngineState,
    stamp_sequence,
    stamp_ticks,
    callbacks,
    over_deadline,
    late,
    deadline_micros,
    audio_thread_id,
    faulted,
    orders_dropped,
    tap_captured_frames,
    tap_dropped_frames,
    applied_seq
);

/// A histogram the sound thread records into and any thread copies out.
pub type SharedHistogram = TimingHistogram<Box<[AtomicU64]>>;

/// The memory both sides see. Everything public here only reads, apart from the two flags noted.
pub struct Shared {
    engine: AtomicEngineState,
    decks: Box<[AtomicDeckState]>,
    durations: SharedHistogram,
    gaps: SharedHistogram,
    fault_text: [AtomicU8; FAULT_TEXT_CAPACITY],
    fault_len: AtomicUsize,
    /// Set by the sound side, taken by the host: the fault event is owed.
    fault_pending: AtomicBool,
    /// Set by any thread, taken by the host.
    device_lost: AtomicBool,
    test_panic: AtomicBool,
}

impl Shared {
    /// The block and its one writer. Not for the sound thread.
    pub fn new(
        decks: usize,
        bucket_width_ms: f64,
        callback_buckets: usize,
        gap_buckets: usize,
    ) -> Result<(Arc<Self>, StatePublisher), SetupError> {
        let histogram = |count: usize| {
            let buckets: Box<[AtomicU64]> = (0..SharedHistogram::buckets_len(count))
                .map(|_| AtomicU64::new(0))
                .collect();
            TimingHistogram::new(bucket_width_ms, count, buckets)
        };
        let shared = Arc::new(Self {
            engine: AtomicEngineState::default(),
            decks: (0..decks).map(|_| AtomicDeckState::default()).collect(),
            durations: histogram(callback_buckets)?,
            gaps: histogram(gap_buckets)?,
            fault_text: std::array::from_fn(|_| AtomicU8::new(0)),
            fault_len: AtomicUsize::new(0),
            fault_pending: AtomicBool::new(false),
            device_lost: AtomicBool::new(false),
            test_panic: AtomicBool::new(false),
        });
        let publisher = StatePublisher {
            shared: Arc::clone(&shared),
        };
        Ok((shared, publisher))
    }

    /// The engine block as the host sees it. Valid while this `Shared` lives.
    pub fn engine_state_ptr(&self) -> *const sh_engine_state {
        std::ptr::from_ref(&self.engine).cast()
    }

    /// One deck's block; `None` past the deck count.
    pub fn deck_state_ptr(&self, deck: usize) -> Option<*const sh_deck_state> {
        self.decks
            .get(deck)
            .map(|state| std::ptr::from_ref(state).cast())
    }

    pub fn deck_count(&self) -> usize {
        self.decks.len()
    }

    pub fn faulted(&self) -> bool {
        self.engine.faulted.load(Ordering::Acquire) != 0
    }

    /// Copies the fault text, as much as fits, and returns the bytes written.
    pub fn fault_text(&self, out: &mut [u8]) -> usize {
        let len = self.fault_len.load(Ordering::Acquire).min(out.len());
        for (to, from) in out.iter_mut().zip(&self.fault_text).take(len) {
            *to = from.load(Ordering::Relaxed);
        }
        len
    }

    /// True once after each fault.
    pub fn take_fault_event(&self) -> bool {
        self.fault_pending.swap(false, Ordering::AcqRel)
    }

    /// Any thread (miniaudio's notification thread): the next event poll reports the device lost.
    pub fn report_device_lost(&self) {
        self.device_lost.store(true, Ordering::Release);
    }

    pub fn take_device_lost(&self) -> bool {
        self.device_lost.swap(false, Ordering::AcqRel)
    }

    pub fn durations(&self) -> &SharedHistogram {
        &self.durations
    }

    pub fn gaps(&self) -> &SharedHistogram {
        &self.gaps
    }

    /// For tests of the fault path: the next buffer panics. Not exported to C.
    #[doc(hidden)]
    pub fn request_test_panic(&self) {
        self.test_panic.store(true, Ordering::Release);
    }

    pub(crate) fn take_test_panic(&self) -> bool {
        self.test_panic.swap(false, Ordering::AcqRel)
    }
}

/// What a deck's block says after a buffer.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct DeckSnapshot {
    /// Interleaved-sample position.
    pub position: f64,
    pub playing: bool,
    /// 0 nothing, 1 a track, 2 stems.
    pub loaded: u64,
    pub length_samples: u64,
    pub stretched: bool,
}

/// The only writer of the state blocks. It belongs to whoever renders.
pub struct StatePublisher {
    shared: Arc<Shared>,
}

impl StatePublisher {
    pub fn shared(&self) -> &Shared {
        &self.shared
    }

    /// A handle for a thread that only reads and reports (the device's notification thread). Not for the sound thread.
    pub fn shared_handle(&self) -> Arc<Shared> {
        Arc::clone(&self.shared)
    }

    /// A buffer starts: the sequence becomes odd.
    pub fn stamp_begin(&mut self) {
        let sequence = &self.shared.engine.stamp_sequence;
        // Relaxed load: this is the only writer. `| 1` keeps it odd whatever came before.
        sequence.store(sequence.load(Ordering::Relaxed) | 1, Ordering::Relaxed);
        fence(Ordering::Release);
    }

    /// The buffer is done at `ticks`: the sequence becomes even.
    pub fn stamp_end(&mut self, ticks: u64) {
        let engine = &self.shared.engine;
        engine.stamp_ticks.store(ticks, Ordering::Release);
        let sequence = engine.stamp_sequence.load(Ordering::Relaxed);
        engine
            .stamp_sequence
            .store((sequence | 1).wrapping_add(1), Ordering::Release);
    }

    /// One deck after a buffer, then the last order applied to it. The peak is separate.
    pub fn publish_deck(&mut self, deck: usize, now: &DeckSnapshot, applied_seq: u64) {
        let Some(state) = self.shared.decks.get(deck) else {
            return;
        };
        let release = Ordering::Release;
        state.position_bits.store(now.position.to_bits(), release);
        state.playing.store(u64::from(now.playing), release);
        state.loaded.store(now.loaded, release);
        state.length_samples.store(now.length_samples, release);
        state.stretched.store(u64::from(now.stretched), release);
        state.applied_seq.store(applied_seq, release);
    }

    /// The last bus-level order applied. Call after what it changed is published.
    pub fn publish_bus(&mut self, applied_seq: u64) {
        self.shared
            .engine
            .applied_seq
            .store(applied_seq, Ordering::Release);
    }

    /// Holds the largest peak since the host last took it (`DeckMixer.ReportPostFaderPeak`).
    pub fn raise_peak(&mut self, deck: usize, peak: f32) {
        let Some(state) = self.shared.decks.get(deck) else {
            return;
        };
        // An error only means the held peak is already as large.
        let _ = state
            .peak_bits
            .fetch_update(Ordering::AcqRel, Ordering::Acquire, |held| {
                (peak > f32::from_bits(held as u32)).then(|| u64::from(peak.to_bits()))
            });
    }

    pub fn count_callback(&mut self) {
        self.shared.engine.callbacks.fetch_add(1, Ordering::Release);
    }

    pub fn publish_timing(&mut self, over_deadline: u64, late: u64, deadline_micros: u64) {
        let engine = &self.shared.engine;
        engine.over_deadline.store(over_deadline, Ordering::Release);
        engine.late.store(late, Ordering::Release);
        engine
            .deadline_micros
            .store(deadline_micros, Ordering::Release);
    }

    pub fn publish_tap(&mut self, captured_frames: u64, dropped_frames: u64) {
        let engine = &self.shared.engine;
        engine
            .tap_captured_frames
            .store(captured_frames, Ordering::Release);
        engine
            .tap_dropped_frames
            .store(dropped_frames, Ordering::Release);
    }

    pub fn count_dropped_order(&mut self) {
        self.shared
            .engine
            .orders_dropped
            .fetch_add(1, Ordering::Release);
    }

    pub fn set_audio_thread_id(&mut self, id: u64) {
        self.shared
            .engine
            .audio_thread_id
            .store(id, Ordering::Release);
    }

    /// Records the first fault: its text, then the flag, then the event owed. No allocation.
    pub fn fault(&mut self, text: &str) {
        let shared = &self.shared;
        if shared.faulted() {
            return;
        }
        let bytes = text.as_bytes();
        for (to, from) in shared.fault_text.iter().zip(bytes) {
            to.store(*from, Ordering::Relaxed);
        }
        shared
            .fault_len
            .store(bytes.len().min(FAULT_TEXT_CAPACITY), Ordering::Release);
        shared.engine.faulted.store(1, Ordering::Release);
        shared.fault_pending.store(true, Ordering::Release);
    }
}
