use wide::f32x4;

use crate::{GrainSource, Samples, SetupError, maths};

use super::{SincKernel, VarispeedParams};

/// Output frames filtered per source window.
pub const BLOCK_FRAMES: usize = 256;

/// Taps filtered side by side: the C#'s `Vector256<float>.Count`.
const LANES: usize = 8;

/// One reader's work buffers. One per deck.
pub struct SincWork<S> {
    /// The window is sized for reads up to this speed.
    max_speed: f32,
    /// Window frames.
    capacity: usize,
    positions: [f64; BLOCK_FRAMES],
    steps: [f32; BLOCK_FRAMES],
    /// interleaved (capacity * 2), left (capacity), right (capacity).
    window: S,
}

impl<S: Samples> SincWork<S> {
    /// Floats of memory [`SincWork::new`] needs.
    pub fn window_len(params: &VarispeedParams) -> usize {
        Self::capacity_for(params).saturating_mul(4)
    }

    pub fn new(params: &VarispeedParams, mut window: S) -> Result<Self, SetupError> {
        if !params.max_speed.is_finite() {
            return Err(SetupError::BadParameter);
        }
        let block = window
            .as_mut()
            .get_mut(..Self::window_len(params))
            .ok_or(SetupError::MemoryTooSmall)?;
        // The C#'s arrays start at zero.
        block.fill(0.0);
        Ok(Self {
            max_speed: libm::fabs(params.max_speed).max(1.0) as f32,
            capacity: Self::capacity_for(params),
            positions: [0.0; BLOCK_FRAMES],
            steps: [0.0; BLOCK_FRAMES],
            window,
        })
    }

    /// A block spans at most BLOCK_FRAMES * max_speed source frames, plus the stretched kernel either side.
    fn capacity_for(params: &VarispeedParams) -> usize {
        let taps = params.taps();
        let max_speed = libm::fabs(params.max_speed).max(1.0);
        (libm::ceil((BLOCK_FRAMES + taps + 2) as f64 * max_speed) as usize)
            .saturating_add(taps + LANES)
    }

    /// Lays out the next block: each frame's read position and step, stopping at the forward boundary or when the
    /// window would overflow.
    fn plan(&mut self, block: &Block, half: usize, src_frame: &mut f64) -> Plan {
        let count = block.max_frames.min(BLOCK_FRAMES);
        let capacity = self.capacity as i64;
        let (mut lo, mut hi) = (f64::MAX, f64::MIN);
        let mut widest = 1.0_f32;
        let slots = self.positions.iter_mut().zip(self.steps.iter_mut());
        for (of, (position, step_slot)) in slots.take(count).enumerate() {
            let along = block.ramp_offset.saturating_add(of + 1) as f32 / block.ramp_frames as f32;
            let step = block.start_speed + (block.end_speed - block.start_speed) * along;
            if step < 0.0 {
                if *src_frame <= 0.0 || block.max_src_frame < 0 {
                    *position = 0.0;
                    *step_slot = f32::NAN;
                    *src_frame = 0.0;
                    continue;
                }
            } else if *src_frame >= block.boundary_frame || *src_frame >= block.max_src_frame as f64
            {
                return Plan {
                    frames: of,
                    stopped: true,
                };
            }

            let next_lo = min(lo, *src_frame);
            let next_hi = max(hi, *src_frame);
            let next_widest = maths::maxf(widest, step.abs());
            if span(next_lo, next_hi, half, next_widest) > capacity {
                return Plan {
                    frames: of,
                    stopped: false,
                };
            }
            lo = next_lo;
            hi = next_hi;
            widest = next_widest;

            *position = *src_frame;
            *step_slot = step;
            *src_frame = max(0.0, *src_frame + f64::from(step));
        }
        Plan {
            frames: count,
            stopped: false,
        }
    }

    /// Filters the planned frames into `out`, which is exactly that long.
    fn render<K: AsRef<[f32]>>(
        &mut self,
        kernel: &SincKernel<K>,
        src: &mut dyn GrainSource,
        out: &mut [f32],
    ) {
        let frames = out.len() / 2;
        if frames == 0 {
            return;
        }
        let half = kernel.taps() / 2;

        let (mut lo, mut hi) = (f64::MAX, f64::MIN);
        let mut widest = 1.0_f32;
        for (&position, &step) in self.positions.iter().zip(self.steps.iter()).take(frames) {
            if step.is_nan() {
                continue;
            }
            lo = min(lo, position);
            hi = max(hi, position);
            widest = maths::maxf(widest, step.abs());
        }
        if lo > hi {
            out.fill(0.0);
            return;
        }

        let reach = reach(half, widest);
        let window_start = (libm::floor(lo) as i64).saturating_sub(reach);
        let window_frames = (libm::floor(hi) as i64)
            .saturating_add(reach)
            .saturating_add(2)
            .saturating_sub(window_start);
        let capacity = self.capacity;
        // The window always fits: `plan` saw to it. Silence, not a panic, should it ever not.
        let Some(window_frames) = usize::try_from(window_frames)
            .ok()
            .filter(|&n| n <= capacity)
        else {
            out.fill(0.0);
            return;
        };
        let Some((interleaved, split)) = self.window.as_mut().split_at_mut_checked(capacity * 2)
        else {
            out.fill(0.0);
            return;
        };
        let Some((left, right)) = split.split_at_mut_checked(capacity) else {
            out.fill(0.0);
            return;
        };
        let Some(interleaved) = interleaved.get_mut(..window_frames * 2) else {
            out.fill(0.0);
            return;
        };
        src.read_frames(window_start, interleaved);
        for ((frame, l), r) in interleaved
            .chunks_exact(2)
            .zip(left.iter_mut())
            .zip(right.iter_mut())
        {
            if let &[a, b] = frame {
                *l = a;
                *r = b;
            }
        }

        let planned = self.positions.iter().zip(self.steps.iter());
        for (frame, (&position, &step)) in out.chunks_exact_mut(2).zip(planned) {
            let filtered = if step.is_nan() {
                None
            } else {
                let pos = position - window_start as f64;
                let width = step.abs();
                if width <= 1.0 {
                    filter_frame(kernel, left, right, pos)
                } else {
                    filter_stretched_frame(kernel, left, right, pos, width)
                }
            };
            let (l, r) = filtered.unwrap_or((0.0, 0.0));
            if let [a, b] = frame {
                *a = l;
                *b = r;
            }
        }
    }
}

/// What one block is planned from.
struct Block {
    max_frames: usize,
    start_speed: f32,
    end_speed: f32,
    ramp_offset: usize,
    ramp_frames: usize,
    boundary_frame: f64,
    max_src_frame: i64,
}

struct Plan {
    frames: usize,
    /// The forward boundary was reached: no more frames after these.
    stopped: bool,
}

/// `Math.Min` on doubles: a not-a-number on either side wins.
fn min(a: f64, b: f64) -> f64 {
    if a.is_nan() || a < b { a } else { b }
}

/// `Math.Max` on doubles: a not-a-number on either side wins.
fn max(a: f64, b: f64) -> f64 {
    if a.is_nan() || a > b { a } else { b }
}

/// Window frames needed to filter reads between `lo` and `hi` with steps up to `widest`.
fn span(lo: f64, hi: f64, half: usize, widest: f32) -> i64 {
    ((libm::floor(hi) - libm::floor(lo)) as i64)
        .saturating_add(reach(half, widest).saturating_mul(2))
        .saturating_add(4)
}

/// Source frames the kernel reaches either side of a read at step `width` (plus one vector of spare taps for the
/// stretched read's rounding up).
fn reach(half: usize, width: f32) -> i64 {
    let extent = half as f32 * maths::maxf(1.0, width);
    i64::from(libm::ceil(f64::from(extent)) as i32) + 1 + LANES as i64
}

/// `Vector256.Sum`: adjacent pairs.
fn sum(x: &[f32; LANES]) -> f32 {
    let &[x0, x1, x2, x3, x4, x5, x6, x7] = x;
    ((x0 + x1) + (x2 + x3)) + ((x4 + x5) + (x6 + x7))
}

/// `acc += weight * samples`, lane by lane, rounded twice as the C# rounds it.
fn accumulate(acc: &mut [f32; LANES], weight: &[f32; LANES], samples: &[f32]) {
    for ((a, w), s) in acc.iter_mut().zip(weight).zip(samples) {
        *a += w * s;
    }
}

/// One frame at up to 1x: the polyphase row for the read's fraction, blended with the next one, over `taps` window
/// frames. `None` if the position is outside the window.
fn filter_frame<K: AsRef<[f32]>>(
    kernel: &SincKernel<K>,
    left: &[f32],
    right: &[f32],
    pos: f64,
) -> Option<(f32, f32)> {
    let (taps, phases) = (kernel.taps(), kernel.phases());
    let i0 = libm::floor(pos) as i64;
    let scaled = (pos - i0 as f64) as f32 * phases as f32;
    let p = (scaled as i32).min(phases as i32 - 1);
    let t = scaled - p as f32;
    let first = usize::try_from(i0 - (taps / 2) as i64 + 1).ok()?;
    let row = usize::try_from(p).ok()?.checked_mul(taps)?;

    let rows = kernel.rows().get(row..row + taps)?;
    let deltas = kernel.row_deltas().get(row..row + taps)?;
    let left = left.get(first..first.checked_add(taps)?)?;
    let right = right.get(first..first.checked_add(taps)?)?;
    let mut acc_l = [0.0_f32; LANES];
    let mut acc_r = [0.0_f32; LANES];
    let vectors = rows
        .chunks_exact(LANES)
        .zip(deltas.chunks_exact(LANES))
        .zip(left.chunks_exact(LANES).zip(right.chunks_exact(LANES)));
    for ((rows, deltas), (left, right)) in vectors {
        let mut weight = [0.0_f32; LANES];
        for ((w, row), delta) in weight.iter_mut().zip(rows).zip(deltas) {
            *w = row + delta * t;
        }
        accumulate(&mut acc_l, &weight, left);
        accumulate(&mut acc_r, &weight, right);
    }
    Some((sum(&acc_l), sum(&acc_r)))
}

/// Eight weights from the fine table, at `base`, `base + step`, ... `None` if a position is outside it.
#[inline]
fn stretched_weights(fine: &[f32], base: f32, step: f32, last: f32) -> Option<[f32; LANES]> {
    let [a, b, c, d] = weights4(
        fine,
        base,
        step,
        last,
        f32x4::from_array([0.0, 1.0, 2.0, 3.0]),
    )?;
    let [e, f, g, h] = weights4(
        fine,
        base,
        step,
        last,
        f32x4::from_array([4.0, 5.0, 6.0, 7.0]),
    )?;
    Some([a, b, c, d, e, f, g, h])
}

/// Four lanes side by side, each operation the C#'s: maxps then minps (the second operand when either is not a number),
/// truncate, then the blend of two neighbours in the table.
#[inline]
fn weights4(fine: &[f32], base: f32, step: f32, last: f32, lanes: f32x4) -> Option<[f32; 4]> {
    let raw = f32x4::splat(base) + lanes * f32x4::splat(step);
    let x = raw.fast_max(f32x4::ZERO).fast_min(f32x4::splat(last));
    let j = x.fast_trunc_int();
    let f = x - f32x4::from_i32x4(j);
    let [a, b, c, d] = j.to_array();
    let pair = |at: i32| fine.get(at as u32 as usize..)?.first_chunk::<2>();
    let (&[a0, a1], &[b0, b1], &[c0, c1], &[d0, d1]) = (pair(a)?, pair(b)?, pair(c)?, pair(d)?);
    let w0 = f32x4::from_array([a0, b0, c0, d0]);
    let w1 = f32x4::from_array([a1, b1, c1, d1]);
    Some((w0 + f * (w1 - w0)).to_array())
}

/// One frame faster than 1x: the kernel stretched by `width` (cutoff divided by it), read from the fine table eight
/// taps at a time, normalised by its weight sum so DC still passes exactly. Taps past the kernel's ends clamp onto
/// its zero ends. `None` if the position is outside the window.
fn filter_stretched_frame<K: AsRef<[f32]>>(
    kernel: &SincKernel<K>,
    left: &[f32],
    right: &[f32],
    pos: f64,
    width: f32,
) -> Option<(f32, f32)> {
    let (half, phases) = (kernel.taps() / 2, kernel.phases());
    let fine = kernel.fine();
    let last_row = fine.len().checked_sub(2)?;
    let extent = half as f32 * width;
    let first = libm::floor(pos - f64::from(extent)) as i64 + 1;
    let last = libm::floor(pos + f64::from(extent)) as i64;
    let lanes = LANES as i64;
    let count = (last - first + lanes) / lanes * lanes; // whole vectors; the extra taps weigh 0
    let per_frame = phases as f32 / width; // fine-table steps per source frame
    let x0 = ((first as f64 - pos) * f64::from(per_frame)) as f32 + (half * phases) as f32;
    let fine_last = last_row as f32;

    let mut acc_w = [0.0_f32; LANES];
    let mut acc_l = [0.0_f32; LANES];
    let mut acc_r = [0.0_f32; LANES];
    for k in (0..usize::try_from(count).ok()?).step_by(LANES) {
        let base = x0 + k as f32 * per_frame;
        // Every index is inside the table already (clamped); should one ever not be, these eight taps weigh 0.
        let Some(w) = stretched_weights(fine, base, per_frame, fine_last) else {
            continue;
        };
        let from = usize::try_from(first + k as i64).ok()?;
        let left = left.get(from..from.checked_add(LANES)?)?;
        let right = right.get(from..from.checked_add(LANES)?)?;
        for (a, weight) in acc_w.iter_mut().zip(&w) {
            *a += weight;
        }
        accumulate(&mut acc_l, &w, left);
        accumulate(&mut acc_r, &w, right);
    }
    let sum_w = sum(&acc_w);
    let scale = if sum_w != 0.0 { 1.0 / sum_w } else { 0.0 };
    Some((sum(&acc_l) * scale, sum(&acc_r) * scale))
}

/// `PolyphaseSincReader.Read`: fills up to `max_frames` frames of interleaved `out` from `src`, advancing `src_frame`,
/// with the speed ramping over `ramp_frames` of which this call starts at `ramp_offset`. Returns the frames written.
/// Never panics: a speed or position it cannot read at gives silence and leaves the position alone, and `max_frames`
/// is held to what `out` has room for.
///
/// Reverse past the start of the track is silence pinned at 0; forward stops at `boundary_frame` or `max_src_frame`.
#[allow(clippy::too_many_arguments)]
pub fn sinc_read<K: AsRef<[f32]>, W: Samples>(
    kernel: &SincKernel<K>,
    work: &mut SincWork<W>,
    src: &mut dyn GrainSource,
    out: &mut [f32],
    max_frames: usize,
    start_speed: f32,
    end_speed: f32,
    ramp_offset: usize,
    ramp_frames: usize,
    src_frame: &mut f64,
    boundary_frame: f64,
    max_src_frame: i64,
) -> usize {
    let max_frames = max_frames.min(out.len() / 2);
    // Written so that a not-a-number fails every comparison and lands here too.
    let readable = start_speed.abs() <= work.max_speed
        && end_speed.abs() <= work.max_speed
        && libm::fabs(*src_frame) <= f64::from(i32::MAX);
    if !readable {
        silence(out, 0, max_frames);
        return max_frames;
    }

    let half = kernel.taps() / 2;
    let mut written = 0;
    while written < max_frames {
        let block = Block {
            max_frames: max_frames - written,
            start_speed,
            end_speed,
            ramp_offset: ramp_offset.saturating_add(written),
            ramp_frames,
            boundary_frame,
            max_src_frame,
        };
        let plan = work.plan(&block, half, src_frame);
        // A single frame that does not fit the window means a ramp run past its end, far beyond the top speed. The
        // C# would never get past it.
        if plan.frames == 0 && !plan.stopped {
            silence(out, written, max_frames);
            return max_frames;
        }
        if let Some(out) = out.get_mut(written * 2..(written + plan.frames) * 2) {
            work.render(kernel, src, out);
        }
        written += plan.frames;
        if plan.stopped {
            break;
        }
    }
    written
}

/// Zeroes the frames `from..to` of `out`.
fn silence(out: &mut [f32], from: usize, to: usize) {
    if let Some(out) = out.get_mut(from * 2..to * 2) {
        out.fill(0.0);
    }
}
