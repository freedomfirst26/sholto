//! Key lock: `TimeStretch/KeyLockStretcher.cs`.
//!
//! Random-access WSOLA (waveform-similarity overlap-add). Every hop (half a grain) it takes one grain of
//! `window_frames` frames from the source, starting at a whole frame within `search_frames` of the rounded nominal
//! playhead, chosen so that its first half best matches what would naturally have followed the previous grain at 1x.
//! The grains overlap-add under a periodic Hann window, which sums to one at a half-window hop. The nominal playhead
//! advances by exactly the speed per output frame, so it never drifts from the vinyl path's; grains are copied at whole
//! frames, so the stretched path never interpolates.
//!
//! The search adds each `f64` sum in exactly the C#'s order: never reorder or split one. The sums of neighbouring lags
//! are independent, so they are run side by side, one vector lane each.

use crate::{GrainSource, Samples, SetupError, Stretcher, maths};

// "No previous grain" (fresh, or after a reset). It is a sentinel, not an `Option`, because the C#'s is: a playhead
// that rounds to this very frame (minus infinity) leaves the stretcher thinking it has no previous grain.
const NO_GRAIN: i64 = i64::MIN;

// Sum of squares (mono L+R over one hop) below which the previous grain's continuation counts as silence: nothing to
// line up with, so the grain is taken at the nominal playhead.
const SILENCE_ENERGY: f64 = 1e-9;

// A candidate this quiet cannot be scored (division by ~0); it is skipped.
const MIN_CANDIDATE_ENERGY: f64 = 1e-12;

// Lags the search scores side by side, in its coarse and its full-rate pass.
const COARSE_LANES: usize = 8;
const FINE_LANES: usize = 8;

/// `KeyLockOptions` (what the sound side reads of it), with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct KeyLockParams {
    pub window_frames: usize,
    pub search_frames: usize,
    pub correlation_decimation: usize,
    pub min_speed: f64,
    pub max_speed: f64,
}

impl Default for KeyLockParams {
    fn default() -> Self {
        Self {
            window_frames: 1536,
            search_frames: 256,
            correlation_decimation: 4,
            min_speed: 0.5,
            max_speed: 2.0,
        }
    }
}

impl KeyLockParams {
    fn hop(&self) -> usize {
        self.window_frames / 2
    }

    // Fine lags reach one coarse step past the search range either way, and each compares one hop.
    fn region_frames(&self) -> usize {
        self.search_frames
            .saturating_mul(2)
            .saturating_add(self.correlation_decimation.saturating_mul(2))
            .saturating_add(self.hop())
    }
}

/// WSOLA over a [`GrainSource`]. One per deck.
pub struct KeyLockStretcher<S> {
    params: KeyLockParams,
    memory: S,
    /// Frames of the current hop already played; equal to the hop when a new one is due.
    ring_read: usize,
    /// Start frame of the previous grain, or [`NO_GRAIN`].
    prev_start: i64,
}

/// The working memory, cut into the C#'s arrays.
struct Buffers<'a> {
    /// Periodic Hann, `W` frames.
    window: &'a mut [f32],
    /// `W` stereo frames read from the source.
    grain: &'a mut [f32],
    /// Second half of the previous grain, windowed (`H` stereo frames).
    tail: &'a mut [f32],
    /// The hop being played out (`H` stereo frames).
    ring: &'a mut [f32],
    /// Stereo read of the search region (never shorter than one hop).
    scratch: &'a mut [f32],
    /// Mono (L+R) of the search region.
    mono: &'a mut [f32],
    /// Mono (L+R) of the previous grain's natural continuation (`H` frames).
    reference: &'a mut [f32],
}

impl<'a> Buffers<'a> {
    fn carve(params: &KeyLockParams, memory: &'a mut [f32]) -> Option<Self> {
        let (w, h, region) = (params.window_frames, params.hop(), params.region_frames());
        let (window, rest) = memory.split_at_mut_checked(w)?;
        let (grain, rest) = rest.split_at_mut_checked(2 * w)?;
        let (tail, rest) = rest.split_at_mut_checked(2 * h)?;
        let (ring, rest) = rest.split_at_mut_checked(2 * h)?;
        let (scratch, rest) = rest.split_at_mut_checked(2 * region.max(h))?;
        let (mono, rest) = rest.split_at_mut_checked(region)?;
        let (reference, _) = rest.split_at_mut_checked(h)?;
        Some(Self {
            window,
            grain,
            tail,
            ring,
            scratch,
            mono,
            reference,
        })
    }

    /// Makes the next hop in `ring` and returns the start frame of the grain it took.
    fn produce_hop(
        &mut self,
        params: &KeyLockParams,
        src: &mut dyn GrainSource,
        position_frames: f64,
        prev_start: i64,
    ) -> i64 {
        let hop = params.hop();
        // Ties go to even, as `Math.Round`; the cast saturates and takes not-a-number to 0, as .NET's does.
        let nominal = libm::rint(position_frames) as i64;
        let mut start = nominal;
        let first = prev_start == NO_GRAIN;

        // The C#'s `long` arithmetic wraps here and in the search; it must not panic.
        if !first && self.load_reference(src, prev_start.wrapping_add(hop as i64)) >= SILENCE_ENERGY
        {
            start = self.search(params, src, nominal);
        }

        src.read_frames(start, self.grain);
        // Both halves are a hop of stereo frames: `grain` is a whole (even) window.
        let Some((head, back)) = self.grain.split_at_checked(2 * hop) else {
            return start;
        };
        let Some((rising, falling)) = self.window.split_at_checked(hop) else {
            return start;
        };

        if first {
            // Nothing to overlap with: the first hop is the source itself, with no fade-in dip.
            for (r, &g) in self.ring.iter_mut().zip(head) {
                *r = g;
            }
        } else {
            let frames = self
                .ring
                .chunks_exact_mut(2)
                .zip(self.tail.chunks_exact(2))
                .zip(head.chunks_exact(2))
                .zip(rising);
            for (((ring, tail), grain), &w) in frames {
                if let ([rl, rr], [tl, tr], [gl, gr]) = (ring, tail, grain) {
                    *rl = tl + gl * w;
                    *rr = tr + gr * w;
                }
            }
        }
        let frames = self
            .tail
            .chunks_exact_mut(2)
            .zip(back.chunks_exact(2))
            .zip(falling);
        for ((tail, grain), &w) in frames {
            if let ([tl, tr], [gl, gr]) = (tail, grain) {
                *tl = gl * w;
                *tr = gr * w;
            }
        }
        start
    }

    /// Reads the previous grain's natural 1x continuation (one hop from `target`) as mono into `reference`; returns
    /// its energy.
    fn load_reference(&mut self, src: &mut dyn GrainSource, target: i64) -> f64 {
        let hop = self.reference.len();
        let Some(stereo) = self.scratch.get_mut(..2 * hop) else {
            return 0.0;
        };
        src.read_frames(target, stereo);
        let mut energy = 0.0_f64;
        for (reference, frame) in self.reference.iter_mut().zip(stereo.chunks_exact(2)) {
            if let [l, r] = frame {
                let v = l + r;
                *reference = v;
                energy += f64::from(v) * f64::from(v);
            }
        }
        energy
    }

    /// The grain start within `search_frames` of `nominal` whose first hop best matches `reference` (normalised
    /// cross-correlation): a decimated coarse pass, then a full-rate pass one coarse step either side of its winner.
    fn search(&mut self, params: &KeyLockParams, src: &mut dyn GrainSource, nominal: i64) -> i64 {
        let hop = self.reference.len();
        let region = self.mono.len();
        let d = params.correlation_decimation;
        let region_start = nominal
            .wrapping_sub(params.search_frames as i64)
            .wrapping_sub(d as i64);
        let Some(stereo) = self.scratch.get_mut(..2 * region) else {
            return nominal;
        };
        src.read_frames(region_start, stereo);
        for (mono, frame) in self.mono.iter_mut().zip(stereo.chunks_exact(2)) {
            if let [l, r] = frame {
                *mono = l + r;
            }
        }
        let mono: &[f32] = self.mono;
        let reference: &[f32] = self.reference;

        let taps = hop / d;
        let first_offset = d; // region offset of lag nominal - search_frames
        let coarse_count = 2 * params.search_frames / d + 1;

        // The coarse pass reads every `d`th frame. Gathered side by side (in `scratch`, whose stereo read is done
        // with), the frames of one lag are neighbours and so are the same frame of neighbouring lags.
        let (packed_mono, packed_rest) = self.scratch.split_at_mut(region);
        for (packed, &v) in packed_mono
            .iter_mut()
            .zip(mono.iter().skip(first_offset).step_by(d))
        {
            *packed = v;
        }
        for (packed, &r) in packed_rest.iter_mut().zip(reference.iter().step_by(d)) {
            *packed = r;
        }
        // The last coarse offset plus a hop ends `d` frames short of the region, so both ranges are inside it.
        let (Some(lags), Some(packed_reference)) = (
            packed_mono.get(..coarse_count - 1 + taps),
            packed_rest.get(..taps),
        ) else {
            return nominal;
        };

        let mut energy = 0.0_f64;
        for &v in lags.iter().take(taps) {
            energy += f64::from(v) * f64::from(v);
        }

        let mut coarse_best = None;
        let mut best_score = f64::NEG_INFINITY;
        let mut consider = |k: usize, cross: f64| {
            if k > 0 {
                // Slide the strided energy one coarse step: drop the frame that left, add the one that entered.
                let leaving = lags.get(k - 1).copied().unwrap_or(0.0);
                let entering = lags.get(k + taps - 1).copied().unwrap_or(0.0);
                let slid = energy + f64::from(entering) * f64::from(entering)
                    - f64::from(leaving) * f64::from(leaving);
                // `Math.Max(0, slid)`: a not-a-number stays one, and minus zero becomes zero.
                energy = if slid <= 0.0 { 0.0 } else { slid };
            }
            if energy < MIN_CANDIDATE_ENERGY {
                return;
            }
            let score = cross / maths::sqrt(energy);
            if score > best_score {
                best_score = score;
                coarse_best = Some(first_offset + k * d);
            }
        };
        let mut k = 0;
        while k + COARSE_LANES <= coarse_count {
            for (lane, &cross) in cross_sums::<COARSE_LANES>(packed_reference, lags, k)
                .iter()
                .enumerate()
            {
                consider(k + lane, cross);
            }
            k += COARSE_LANES;
        }
        for k in k..coarse_count {
            let [cross] = cross_sums::<1>(packed_reference, lags, k);
            consider(k, cross);
        }
        let Some(coarse_best) = coarse_best else {
            return nominal;
        };

        // A coarse winner is at least `d`, so this cannot go below 0.
        let fine_from = coarse_best.saturating_sub(d);
        let fine_to = (region - hop).min(coarse_best + d);
        let mut fine_best = coarse_best;
        best_score = f64::NEG_INFINITY;
        let mut consider = |offset: usize, cross: f64, e: f64| {
            if e < MIN_CANDIDATE_ENERGY {
                return;
            }
            let score = cross / maths::sqrt(e);
            if score > best_score {
                best_score = score;
                fine_best = offset;
            }
        };
        let mut offset = fine_from;
        while offset + FINE_LANES <= fine_to + 1 {
            let (cross, e) = cross_and_energy::<FINE_LANES>(reference, mono, offset);
            for (lane, (&cross, &e)) in cross.iter().zip(e.iter()).enumerate() {
                consider(offset + lane, cross, e);
            }
            offset += FINE_LANES;
        }
        for offset in offset..=fine_to {
            let ([cross], [e]) = cross_and_energy::<1>(reference, mono, offset);
            consider(offset, cross, e);
        }
        region_start.wrapping_add(fine_best as i64)
    }
}

/// The cross-correlation of `reference` with the lags `from..from + N` of `signal`: lane `n` is
/// `sum(reference[i] * signal[from + n + i])`, added in order of `i`. `signal` must reach
/// `from + N - 1 + reference.len()`; a shorter one ends the sums early.
fn cross_sums<const N: usize>(reference: &[f32], signal: &[f32], from: usize) -> [f64; N] {
    let mut cross = [0.0_f64; N];
    let windows = signal.get(from..).unwrap_or_default().windows(N);
    for (&r, window) in reference.iter().zip(windows) {
        if let Some(window) = window.first_chunk::<N>() {
            for (cross, &v) in cross.iter_mut().zip(window) {
                *cross += f64::from(r) * f64::from(v);
            }
        }
    }
    cross
}

/// [`cross_sums`], with the energy of each lag beside it.
fn cross_and_energy<const N: usize>(
    reference: &[f32],
    signal: &[f32],
    from: usize,
) -> ([f64; N], [f64; N]) {
    let mut cross = [0.0_f64; N];
    let mut energy = [0.0_f64; N];
    let windows = signal.get(from..).unwrap_or_default().windows(N);
    for (&r, window) in reference.iter().zip(windows) {
        if let Some(window) = window.first_chunk::<N>() {
            for ((cross, energy), &v) in cross.iter_mut().zip(energy.iter_mut()).zip(window) {
                *cross += f64::from(r) * f64::from(v);
                *energy += f64::from(v) * f64::from(v);
            }
        }
    }
    (cross, energy)
}

impl<S: Samples> KeyLockStretcher<S> {
    /// Floats of memory: window, grain (stereo), tail (stereo hop), ring (stereo hop), scratch (stereo region),
    /// mono region and reference hop.
    pub fn memory_len(params: &KeyLockParams) -> usize {
        let (window, hop, region) = (params.window_frames, params.hop(), params.region_frames());
        // Saturating, so that an absurd option is `MemoryTooSmall` rather than an overflow.
        window
            .saturating_mul(3)
            .saturating_add(hop.saturating_mul(4))
            .saturating_add(region.max(hop).saturating_mul(2))
            .saturating_add(region)
            .saturating_add(hop)
    }

    pub fn new(params: &KeyLockParams, mut memory: S) -> Result<Self, SetupError> {
        let window = params.window_frames;
        if window < 4
            || !window.is_multiple_of(2)
            || params.correlation_decimation < 1
            || params.correlation_decimation > window / 2
        {
            return Err(SetupError::BadParameter);
        }
        let Some(used) = memory.as_mut().get_mut(..Self::memory_len(params)) else {
            return Err(SetupError::MemoryTooSmall);
        };
        // The C#'s arrays start at zero; lent memory may not.
        used.fill(0.0);
        // The window leads the memory. The cosine is taken in `f64` and only the result rounded to `f32`.
        for (n, w) in used.iter_mut().take(window).enumerate() {
            let phase = 2.0 * core::f64::consts::PI * n as f64 / window as f64;
            *w = (0.5 - 0.5 * maths::cos(phase)) as f32;
        }
        Ok(Self {
            params: *params,
            memory,
            ring_read: params.hop(),
            prev_start: NO_GRAIN,
        })
    }
}

impl<S: Samples> Stretcher for KeyLockStretcher<S> {
    fn reset(&mut self) {
        self.prev_start = NO_GRAIN;
        self.ring_read = self.params.hop();
    }

    fn render(
        &mut self,
        src: &mut dyn GrainSource,
        out: &mut [f32],
        position_frames: &mut f64,
        start_speed: f32,
        end_speed: f32,
    ) -> usize {
        let frames = out.len() / 2;
        let end = src.frame_count() as i64 - 1;
        // A not-a-number playhead is not "at the end": it renders, as in the C#.
        if frames == 0 || *position_frames >= end as f64 {
            return 0;
        }
        let hop = self.params.hop();
        // `new` checked the length, so this only fails if the lender's slice shrank.
        let Some(mut buffers) = Buffers::carve(&self.params, self.memory.as_mut()) else {
            return 0;
        };

        for (i, frame) in out.chunks_exact_mut(2).enumerate() {
            if self.ring_read == hop {
                self.prev_start =
                    buffers.produce_hop(&self.params, src, *position_frames, self.prev_start);
                self.ring_read = 0;
            }
            if let Some(ready) = buffers.ring.chunks_exact(2).nth(self.ring_read) {
                frame.copy_from_slice(ready);
            }
            self.ring_read += 1;

            // Same per-frame step as the providers' ramped reads.
            let step = start_speed + (end_speed - start_speed) * ((i + 1) as f32 / frames as f32);
            *position_frames += f64::from(step);
            if *position_frames >= end as f64 {
                return i + 1;
            }
        }
        frames
    }
}
