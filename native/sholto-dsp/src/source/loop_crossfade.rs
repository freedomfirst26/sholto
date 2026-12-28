//! `Stems/StemLoopCrossfade.cs`: the crossfade after a loop wrap, from the track's natural continuation past loop-out
//! into the audio from loop-in.

use super::STEM_COUNT;
use super::loop_tails::Tail;

#[derive(Default)]
pub(super) struct LoopCrossfade {
    /// The tail taken at the wrap; a tail built during the fade does not change the ramp.
    active: Option<Tail>,
    /// Frames left to fade.
    remaining: usize,
}

impl LoopCrossfade {
    pub(super) fn is_active(&self) -> bool {
        self.remaining > 0 && self.active.is_some()
    }

    /// The pool slot being read, which must not be overwritten.
    pub(super) fn slot(&self) -> Option<usize> {
        self.active.map(|tail| tail.slot)
    }

    /// Starts a fade unless one is running: a loop shorter than the fade wraps again mid-ramp, and restarting would
    /// click.
    pub(super) fn arm_if_idle(&mut self, tail: Tail) {
        if self.remaining == 0 {
            self.active = Some(tail);
            self.remaining = tail.frames;
        }
    }

    /// Blends the tail into the start of `fresh`, resuming where the last call stopped. The stem gains are applied
    /// here, so a stem muted during playback stays muted across the seam.
    pub(super) fn mix(
        &mut self,
        fresh: &mut [f32],
        stems: [&[f32]; STEM_COUNT],
        gains: [f32; STEM_COUNT],
    ) {
        let Some(tail) = self.active else {
            return;
        };
        let frames = self.remaining.min(fresh.len() / 2);
        let consumed = tail.frames - self.remaining;
        let inv_total = 1.0_f32 / tail.frames as f32;
        let [t0, t1, t2, t3] = stems.map(|stem| stem.get(consumed * 2..).unwrap_or(&[]));
        let [g0, g1, g2, g3] = gains;
        let tail_frames = t0
            .chunks_exact(2)
            .zip(t1.chunks_exact(2))
            .zip(t2.chunks_exact(2))
            .zip(t3.chunks_exact(2));
        for (f, (out, (((a, b), c), d))) in fresh
            .chunks_exact_mut(2)
            .zip(tail_frames)
            .take(frames)
            .enumerate()
        {
            let ([left, right], &[a0, a1], &[b0, b1], &[c0, c1], &[d0, d1]) = (out, a, b, c, d)
            else {
                continue;
            };
            let tail_left = a0 * g0 + b0 * g1 + c0 * g2 + d0 * g3;
            let tail_right = a1 * g0 + b1 * g1 + c1 * g2 + d1 * g3;
            let ramp = (consumed + f) as f32 * inv_total;
            let one_minus = 1.0_f32 - ramp;
            *left = tail_left * one_minus + *left * ramp;
            *right = tail_right * one_minus + *right * ramp;
        }
        self.remaining -= frames;
        if self.remaining == 0 {
            self.active = None;
        }
    }
}
