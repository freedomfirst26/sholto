//! `Mixing/PeakLimiter.cs`.
//!
//! Per frame: the gain that would put the frame exactly on the ceiling (1 when under it); the lowest of those over the
//! last lookahead + 1 frames; that, recovering towards 1 with the release time constant; its average over the lookahead
//! window. The audio is delayed by the lookahead, so the average has finished falling when its peak is played. Below
//! the ceiling the gain is exactly 1 and the pair is only delayed. A last clamp at the ceiling catches float rounding.

use crate::{Samples, SetupError, fx::smooth::db_to_gain, maths};

/// `GainStagingOptions` (the limiter's part), with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct LimiterParams {
    pub ceiling_db: f64,
    pub lookahead_ms: f64,
    pub release_ms: f64,
}

impl Default for LimiterParams {
    fn default() -> Self {
        Self {
            ceiling_db: -1.0,
            lookahead_ms: 1.5,
            release_ms: 80.0,
        }
    }
}

impl LimiterParams {
    pub fn lookahead_frames(&self, sample_rate: u32) -> usize {
        libm::rint(self.lookahead_ms * f64::from(sample_rate) / 1000.0).max(0.0) as usize
    }
}

/// A look-ahead peak limiter on one stereo pair. `S` holds the delay line, the sliding minimum's values and the box
/// average, in that order; `I` holds the sliding minimum's frame numbers.
pub struct PeakLimiter<S, I> {
    ceiling: f32,
    lookahead: usize,
    floats: S,
    frames: I,
    release_alpha: f32,
    delay_pos: usize,
    // The sliding minimum: a monotonic deque in a ring (values rise front to back).
    min_queue: MinQueue,
    /// Frames processed since construction.
    frame: i64,
    box_pos: usize,
    box_sum: f64,
    released: f32,
}

/// Where the sliding minimum's deque starts in its ring, and how many entries it holds.
#[derive(Clone, Copy)]
struct MinQueue {
    head: usize,
    count: usize,
}

impl MinQueue {
    /// Adds this frame's gain and drops what has left the window, as long as the ring.
    fn push(&mut self, values: &mut [f32], stamps: &mut [i64], frame: i64, value: f32) {
        let window = values.len();
        if window == 0 {
            return;
        }
        // Drop from the front what has left [frame - window + 1, frame]; this leaves at most window - 1 entries.
        while self.count > 0
            && stamps
                .get(self.head)
                .is_some_and(|&stamp| stamp <= frame - window as i64)
        {
            self.head = (self.head + 1) % window;
            self.count -= 1;
        }
        // Drop from the back everything not lower than the new value: it can never be the minimum again.
        while self.count > 0 {
            let back = (self.head + self.count - 1) % window;
            if values.get(back).is_some_and(|&held| held < value) {
                break;
            }
            self.count -= 1;
        }
        let slot = (self.head + self.count) % window;
        if let (Some(into), Some(stamp)) = (values.get_mut(slot), stamps.get_mut(slot)) {
            *into = value;
            *stamp = frame;
            self.count += 1;
        }
    }
}

impl<S: Samples, I: AsRef<[i64]> + AsMut<[i64]>> PeakLimiter<S, I> {
    /// Delay (stereo lookahead), minimum values (lookahead + 1), box (lookahead, at least 1).
    pub fn floats_len(sample_rate: u32, params: &LimiterParams) -> usize {
        let lookahead = params.lookahead_frames(sample_rate);
        lookahead
            .saturating_mul(2)
            .saturating_add(lookahead.saturating_add(1))
            .saturating_add(lookahead.max(1))
    }

    pub fn frames_len(sample_rate: u32, params: &LimiterParams) -> usize {
        params.lookahead_frames(sample_rate).saturating_add(1)
    }

    pub fn new(
        sample_rate: u32,
        params: &LimiterParams,
        mut floats: S,
        mut frames: I,
    ) -> Result<Self, SetupError> {
        if floats.as_mut().len() < Self::floats_len(sample_rate, params)
            || frames.as_mut().len() < Self::frames_len(sample_rate, params)
        {
            return Err(SetupError::MemoryTooSmall);
        }
        let lookahead = params.lookahead_frames(sample_rate);
        let release_alpha = if params.release_ms <= 0.0 {
            1.0
        } else {
            (1.0 - maths::exp(-1000.0 / (params.release_ms * f64::from(sample_rate)))) as f32
        };
        // The memory may have been used before: an empty delay line, and a box full of ones.
        let box_len = lookahead.max(1);
        let box_start = lookahead * 2 + lookahead + 1;
        floats.as_mut().fill(0.0);
        if let Some(boxed) = floats.as_mut().get_mut(box_start..box_start + box_len) {
            boxed.fill(1.0);
        }
        frames.as_mut().fill(0);
        Ok(Self {
            ceiling: db_to_gain(params.ceiling_db) as f32,
            lookahead,
            floats,
            frames,
            release_alpha,
            delay_pos: 0,
            min_queue: MinQueue { head: 0, count: 0 },
            frame: 0,
            box_pos: 0,
            box_sum: box_len as f64,
            released: 1.0,
        })
    }

    pub fn latency_frames(&self) -> usize {
        self.lookahead
    }

    pub fn ceiling(&self) -> f32 {
        self.ceiling
    }

    /// Limits the pair starting at channel `offset` of interleaved `buf`, in place.
    pub fn process(&mut self, buf: &mut [f32], channels: usize, offset: usize) {
        if channels == 0 {
            return;
        }
        let lookahead = self.lookahead;
        let window = lookahead + 1;
        let ceiling = self.ceiling;
        // `new` checked the lengths, so none of these fails.
        let Some((delay, rest)) = self.floats.as_mut().split_at_mut_checked(lookahead * 2) else {
            return;
        };
        let Some((values, rest)) = rest.split_at_mut_checked(window) else {
            return;
        };
        let Some(boxed) = rest.get_mut(..lookahead.max(1)) else {
            return;
        };
        let Some(stamps) = self.frames.as_mut().get_mut(..window) else {
            return;
        };

        for f in 0..buf.len() / channels {
            let start = (f * channels).saturating_add(offset);
            let Some([left, right]) = buf
                .get_mut(start..)
                .and_then(|tail| tail.first_chunk_mut::<2>())
            else {
                break;
            };
            let (l, r) = (*left, *right);

            let peak = maths::maxf(libm::fabsf(l), libm::fabsf(r));
            let need = if peak > ceiling { ceiling / peak } else { 1.0 };
            self.min_queue.push(values, stamps, self.frame, need);
            let held = values.get(self.min_queue.head).copied().unwrap_or(need);

            let mut released = self.released + (1.0 - self.released) * self.release_alpha;
            if released > held {
                released = held;
            }
            self.released = released;

            if let Some(oldest) = boxed.get_mut(self.box_pos) {
                // The difference is taken in f32 and then widened, as in C#.
                self.box_sum += f64::from(released - *oldest);
                *oldest = released;
            }
            self.box_pos += 1;
            if self.box_pos == boxed.len() {
                self.box_pos = 0;
            }
            let mut gain = (self.box_sum / boxed.len() as f64) as f32;
            if gain > 1.0 {
                gain = 1.0;
            }

            let (mut out_l, mut out_r) = (l, r);
            if lookahead > 0 {
                if let Some([held_l, held_r]) = delay
                    .get_mut(self.delay_pos * 2..)
                    .and_then(|tail| tail.first_chunk_mut::<2>())
                {
                    (out_l, out_r) = (*held_l, *held_r);
                    (*held_l, *held_r) = (l, r);
                }
                self.delay_pos += 1;
                if self.delay_pos == lookahead {
                    self.delay_pos = 0;
                }
            }

            if gain < 1.0 {
                out_l *= gain;
                out_r *= gain;
            }
            *left = clamp_to(out_l, ceiling);
            *right = clamp_to(out_r, ceiling);
            self.frame += 1;
        }
        // The running sum drifts by float rounding over hours; re-sum it once per buffer (a few dozen adds).
        let mut sum = 0.0_f64;
        for &gain in boxed.iter() {
            sum += f64::from(gain);
        }
        self.box_sum = sum;
    }
}

/// `Math.Clamp(value, -ceiling, ceiling)`. Unlike `f32::clamp` it cannot panic on a ceiling that is not a number.
fn clamp_to(value: f32, ceiling: f32) -> f32 {
    if value < -ceiling {
        -ceiling
    } else if value > ceiling {
        ceiling
    } else {
        value
    }
}
