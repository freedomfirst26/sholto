//! `Stems/StemLoopTail.cs`: each stem's audio just past loop-out, captured when the loop is set and faded out over the
//! frames after every wrap. The C# allocates a new tail each time; here they come from a fixed pool of
//! [`LOOP_TAILS`], laid out slot by slot, stem by stem.

use super::{LOOP_TAILS, STEM_COUNT};

/// A captured tail: where it is in the pool and how long it is (shorter than the fade near the end of the track).
#[derive(Clone, Copy)]
pub(super) struct Tail {
    pub(super) slot: usize,
    pub(super) frames: usize,
}

pub(super) struct LoopTails<M> {
    memory: M,
    /// Floats of one stem's tail: the loop fade, interleaved stereo.
    stem_len: usize,
    /// What `_loopTail` holds in C#: the tail the next wrap fades from.
    published: Option<Tail>,
}

impl<M: AsRef<[f32]> + AsMut<[f32]>> LoopTails<M> {
    pub(super) fn new(memory: M, fade_frames: usize) -> Self {
        Self {
            memory,
            stem_len: fade_frames * 2,
            published: None,
        }
    }

    pub(super) fn published(&self) -> Option<Tail> {
        self.published
    }

    pub(super) fn clear(&mut self) {
        self.published = None;
    }

    /// `BuildLoopTail`. `length` is the track's, in interleaved samples; `busy` is the slot a crossfade is reading,
    /// which is never overwritten. No audio past `loop_end` means no tail.
    pub(super) fn build(
        &mut self,
        stems: [&[f32]; STEM_COUNT],
        length: usize,
        loop_end: usize,
        busy: Option<usize>,
    ) {
        self.published = None;
        let frames = (length.saturating_sub(loop_end) / 2).min(self.stem_len / 2);
        if frames == 0 {
            return;
        }
        let Some(slot) = (0..LOOP_TAILS).find(|&slot| Some(slot) != busy) else {
            return;
        };
        let slot_len = STEM_COUNT * self.stem_len;
        let Some(memory) = self
            .memory
            .as_mut()
            .get_mut(slot * slot_len..(slot + 1) * slot_len)
        else {
            return;
        };
        for (tail, stem) in memory.chunks_exact_mut(self.stem_len).zip(stems) {
            let (Some(tail), Some(source)) = (
                tail.get_mut(..frames * 2),
                stem.get(loop_end..loop_end + frames * 2),
            ) else {
                return;
            };
            tail.copy_from_slice(source);
        }
        self.published = Some(Tail { slot, frames });
    }

    /// The four stems' tails of one slot; `None` only for a slot or a memory that cannot hold them.
    pub(super) fn stems(&self, slot: usize) -> Option<[&[f32]; STEM_COUNT]> {
        let slot_len = STEM_COUNT * self.stem_len;
        let memory = self
            .memory
            .as_ref()
            .get(slot * slot_len..(slot + 1) * slot_len)?;
        let (first, rest) = memory.split_at_checked(self.stem_len)?;
        let (second, rest) = rest.split_at_checked(self.stem_len)?;
        let (third, fourth) = rest.split_at_checked(self.stem_len)?;
        Some([first, second, third, fourth])
    }
}
