use crate::grain::{StemGrainSource, StemMix, StereoGrainSource};
use crate::resample::{SincKernel, SincWork, sinc_read};
use crate::{Samples, SetupError, Stretcher};

use super::fade_in::FadeIn;
use super::loop_crossfade::LoopCrossfade;
use super::loop_tails::LoopTails;
use super::stem_sum::sum_stems;
use super::{Audio, LOOP_TAILS, LoopBounds, STEM_COUNT, SourceParams};

/// The speed across one buffer: from where the last one ended to what is asked for now.
#[derive(Clone, Copy)]
struct Ramp {
    start: f32,
    end: f32,
}

impl Ramp {
    fn is_unity(self) -> bool {
        self.start == 1.0 && self.end == 1.0
    }
}

/// One deck's playhead and everything that reads at it: the track or the stems, varispeed, key lock, seek declick and
/// loop wrap. All on the sound thread: orders are applied between reads.
///
/// Which of the C#'s two providers a read behaves as is decided by the [`Audio`] it is lent: `Track` is
/// `ScratchDataProvider` (no gains, no loop), `Stems` is `StemMixDataProvider`.
pub struct DeckSource<T, W, M> {
    stretcher: T,
    work: SincWork<W>,
    loop_tails: LoopTails<M>,
    /// `VarispeedOptions.MaxSpeed`, either way.
    max_speed: f32,
    key_lock_min_speed: f64,
    key_lock_max_speed: f64,
    loop_fade_frames: usize,
    /// The track's length in interleaved samples.
    length: i64,
    /// The playhead in interleaved samples.
    position: f64,
    /// A seek not yet taken by a read.
    pending_seek: Option<i64>,
    /// The length of stems waiting to take over at the next read.
    pending_stems: Option<i64>,
    /// Whether the stem state below belongs to stems that have played.
    on_stems: bool,
    speed: f32,
    /// The clamped speed the last read ended on; not a number before the first, which starts at its own speed.
    last_speed: f32,
    key_lock: bool,
    last_stretched: bool,
    gains: [f32; STEM_COUNT],
    loop_bounds: Option<LoopBounds>,
    fade_in: FadeIn,
    crossfade: LoopCrossfade,
}

impl<T: Stretcher, W: Samples, M: Samples> DeckSource<T, W, M> {
    /// Floats of memory for the loop tails.
    pub fn loop_tails_len(params: &SourceParams) -> usize {
        LOOP_TAILS * STEM_COUNT * params.loop_fade_frames() * 2
    }

    pub fn new(
        params: &SourceParams,
        stretcher: T,
        work: SincWork<W>,
        mut loop_tails: M,
    ) -> Result<Self, SetupError> {
        if loop_tails.as_mut().len() < Self::loop_tails_len(params) {
            return Err(SetupError::MemoryTooSmall);
        }
        let loop_fade_frames = params.loop_fade_frames();
        Ok(Self {
            stretcher,
            work,
            loop_tails: LoopTails::new(loop_tails, loop_fade_frames),
            max_speed: libm::fabs(params.varispeed.max_speed) as f32,
            key_lock_min_speed: params.key_lock.min_speed,
            key_lock_max_speed: params.key_lock.max_speed,
            loop_fade_frames,
            length: 0,
            position: 0.0,
            pending_seek: None,
            pending_stems: None,
            on_stems: false,
            speed: 1.0,
            last_speed: f32::NAN,
            key_lock: false,
            last_stretched: false,
            gains: [1.0; STEM_COUNT],
            loop_bounds: None,
            fade_in: FadeIn::default(),
            crossfade: LoopCrossfade::default(),
        })
    }

    /// A new track of `length` interleaved samples: what a new provider is in C#. Position 0, no loop, every stem at 1.
    /// Speed and key lock are kept.
    pub fn load(&mut self, length: u64) {
        self.length = to_samples(length);
        self.position = 0.0;
        self.pending_seek = None;
        self.pending_stems = None;
        self.on_stems = false;
        self.fade_in = FadeIn::default();
        self.reset_stem_state();
        self.restart_reading();
    }

    /// The handover from the track to its stems (`HandoverFeed` and `StartAt`): the next read takes `Audio::Stems`,
    /// from where the track had reached (a seek not yet taken included), fading from the last frame played.
    ///
    /// Gains and a loop set since [`DeckSource::load`] belong to the incoming stems and are kept; replacing stems that
    /// are already there starts from the defaults. A read into an empty buffer makes the handover at once and reads
    /// nothing: the C#'s `HandOverTo(next, now: true)`, for a deck that is not playing.
    pub fn switch_to_stems(&mut self, length: u64) {
        if self.on_stems || self.pending_stems.is_some() {
            self.reset_stem_state();
        }
        self.pending_stems = Some(to_samples(length));
    }

    /// Fills interleaved `out` and returns the frames written; samples past them are left as they were. Zero frames
    /// for a non-empty `out` is the end of the track.
    pub fn read<K: AsRef<[f32]>>(
        &mut self,
        kernel: &SincKernel<K>,
        audio: Audio<'_>,
        out: &mut [f32],
    ) -> usize {
        if let Some(length) = self.pending_stems.take() {
            self.start_stems(length);
            if out.is_empty() {
                return 0;
            }
        }

        // The seek is taken once, here, so nothing can overwrite it half way through a buffer.
        let seeked = self.pending_seek.is_some();
        if let Some(target) = self.pending_seek.take() {
            self.position = target as f64;
            self.fade_in.arm();
        }

        let speed = self.clamped_speed();
        let ramp = Ramp {
            start: if self.last_speed.is_nan() {
                speed
            } else {
                self.last_speed
            },
            end: speed,
        };
        self.last_speed = speed;

        let written = match audio {
            Audio::Track(track) => self.read_track(kernel, track, out, ramp, seeked),
            Audio::Stems(stems) => self.read_stems(kernel, stems, out, ramp, seeked),
        };
        if let Some(produced) = out.get_mut(..written * 2) {
            self.fade_in.apply(produced);
        }
        written
    }

    /// Takes effect at the top of the next read; [`DeckSource::position`] reports it at once.
    pub fn seek(&mut self, sample: u64) {
        self.pending_seek = Some(to_samples(sample).min(self.length));
    }

    /// Interleaved-sample position; a seek not yet taken is reported as the position.
    pub fn position(&self) -> u64 {
        match self.pending_seek {
            Some(target) => target as u64,
            None => self.position as u64,
        }
    }

    /// The fractional interleaved-sample position, for the state block. Reports a pending seek the same way.
    pub fn position_exact(&self) -> f64 {
        match self.pending_seek {
            Some(target) => target as f64,
            None => self.position,
        }
    }

    /// Not-a-number is ignored.
    pub fn set_speed(&mut self, speed: f32) {
        // Read once, it would leave the position not a number too.
        if !speed.is_nan() {
            self.speed = speed;
        }
    }

    pub fn set_key_lock(&mut self, on: bool) {
        self.key_lock = on;
    }

    pub fn set_stem_gain(&mut self, stem: usize, gain: f32) {
        // As the C# switch: any number past the third stem is the last one.
        if let Some(slot) = self.gains.get_mut(stem.min(STEM_COUNT - 1)) {
            *slot = gain;
        }
    }

    pub fn set_loop(&mut self, bounds: Option<LoopBounds>) {
        self.loop_bounds = bounds;
    }

    /// `BuildLoopTail`: copies the audio just past `loop_end` into the pool. Call before [`DeckSource::set_loop`] with a
    /// new end.
    pub fn build_loop_tail(&mut self, stems: [&[f32]; STEM_COUNT], loop_end: u64) {
        let length = self.pending_stems.unwrap_or(self.length);
        let length = stems_length(stems, length);
        let loop_end = usize::try_from(loop_end).unwrap_or(usize::MAX);
        self.loop_tails
            .build(stems, length, loop_end, self.crossfade.slot());
    }

    /// Whether the last read took the key lock path.
    pub fn stretched(&self) -> bool {
        self.last_stretched
    }

    /// Everything a new stem provider starts without.
    fn reset_stem_state(&mut self) {
        self.gains = [1.0; STEM_COUNT];
        self.loop_bounds = None;
        self.loop_tails.clear();
        self.crossfade = LoopCrossfade::default();
    }

    /// Everything a new provider's read path starts without.
    fn restart_reading(&mut self) {
        self.last_speed = f32::NAN;
        self.last_stretched = false;
        self.stretcher.reset();
    }

    /// `StartAt`: takes over where the track had reached, without a seek's declick.
    fn start_stems(&mut self, length: i64) {
        let position = to_samples(self.position()) & !1;
        self.length = length;
        self.position = position.min(length).max(0) as f64;
        self.pending_seek = None;
        self.on_stems = true;
        self.fade_in.disarm();
        self.restart_reading();
    }

    /// `Math.Clamp` to the top speed either way. Not `f32::clamp`, which panics on a limit that is not a number.
    fn clamped_speed(&self) -> f32 {
        if self.speed < -self.max_speed {
            -self.max_speed
        } else if self.speed > self.max_speed {
            self.max_speed
        } else {
            self.speed
        }
    }

    /// Picks the path for this buffer. Key lock stretches whenever it is on, the speed is off unity and both ends of
    /// the ramp are inside the stretch range. A seek, a carry or a change of path forgets the stretcher's last grain
    /// and declicks.
    fn choose_path(&mut self, ramp: Ramp, moved: bool) -> bool {
        let stretched = self.key_lock
            && !ramp.is_unity()
            && self.in_key_lock_range(ramp.start)
            && self.in_key_lock_range(ramp.end);
        if moved || stretched != self.last_stretched {
            self.stretcher.reset();
            self.fade_in.arm();
            self.last_stretched = stretched;
        }
        stretched
    }

    fn in_key_lock_range(&self, speed: f32) -> bool {
        f64::from(speed) >= self.key_lock_min_speed && f64::from(speed) <= self.key_lock_max_speed
    }

    /// `ScratchDataProvider.ReadBytes`.
    fn read_track<K: AsRef<[f32]>>(
        &mut self,
        kernel: &SincKernel<K>,
        track: &[f32],
        out: &mut [f32],
        ramp: Ramp,
        seeked: bool,
    ) -> usize {
        let length = self.length.min(track.len() as i64);
        let track = track.get(..length as usize).unwrap_or(track);
        let stretched = self.choose_path(ramp, seeked);

        let out_frames = out.len() / 2;
        let max_src_frame = length / 2 - 2; // forward reads stop here
        let mut src_frame = self.position / 2.0;
        let written;

        if stretched {
            let mut grains = StereoGrainSource::new(track);
            let buffer = out.get_mut(..out_frames * 2).unwrap_or_default();
            written =
                self.stretcher
                    .render(&mut grains, buffer, &mut src_frame, ramp.start, ramp.end);
        } else if ramp.is_unity() {
            // Snap to the frame and copy, so playback after any excursion off 1x is bit-exact again. A fast fling
            // into the end of the track lands a few frames past it: that is the end, not a read.
            let ipos = ((self.position as i64) & !1).min(length);
            let frames = ((length - ipos) / 2).clamp(0, out_frames as i64) as usize;
            let from = ipos as usize;
            if let (Some(dst), Some(src)) = (
                out.get_mut(..frames * 2),
                track.get(from..from + frames * 2),
            ) {
                dst.copy_from_slice(src);
            }
            src_frame = (ipos / 2 + frames as i64) as f64;
            written = frames;
        } else {
            // Reverse past the start of the track is silence pinned at 0, never a short read: the DJ is still holding
            // the platter. Speed 0 re-emits the same position.
            let mut grains = StereoGrainSource::new(track);
            written = sinc_read(
                kernel,
                &mut self.work,
                &mut grains,
                out,
                out_frames,
                ramp.start,
                ramp.end,
                0,
                out_frames,
                &mut src_frame,
                max_src_frame as f64,
                max_src_frame,
            );
        }

        self.position = src_frame * 2.0;
        written
    }

    /// `StemMixDataProvider.ReadBytes`.
    fn read_stems<K: AsRef<[f32]>>(
        &mut self,
        kernel: &SincKernel<K>,
        stems: [&[f32]; STEM_COUNT],
        out: &mut [f32],
        ramp: Ramp,
        seeked: bool,
    ) -> usize {
        self.on_stems = true;
        let length = stems_length(stems, self.length);
        let stems = stems.map(|stem| stem.get(..length).unwrap_or(stem));
        let looping = self.looping();
        // The tail this buffer's wraps arm from.
        let tail = self.loop_tails.published();

        // A playhead at or past loop-out (the loop was halved or resized behind it, or a seek landed past it) is
        // carried back before either path reads, so both only ever start a buffer before loop-out.
        let carried = self.carry_into_loop(looping);
        let stretched = self.choose_path(ramp, seeked || carried);

        let out_frames = out.len() / 2;
        if stretched {
            return self.read_stretched(stems, out, ramp, looping);
        }

        // Each turn fills up to the next boundary, loop-out or the end of the track, then wraps or stops. A single
        // buffer survives any number of wraps.
        let mut written = 0;
        while written < out_frames {
            let Some(rest) = out.get_mut(written * 2..) else {
                break;
            };
            let produced = self.read_chunk(
                kernel,
                stems,
                rest,
                out_frames - written,
                ramp,
                written,
                out_frames,
                looping,
            );
            if produced == 0 {
                break;
            }

            if self.crossfade.is_active()
                && let Some(slot) = self.crossfade.slot()
                && let Some(tail_stems) = self.loop_tails.stems(slot)
                && let Some(fresh) = rest.get_mut(..produced * 2)
            {
                self.crossfade.mix(fresh, tail_stems, self.gains);
            }

            written += produced;

            // Subtract the period rather than snapping to loop-in, so the fraction of a sample carries over the seam.
            if let Some((start, end)) = looping
                && self.position >= end as f64
            {
                self.position -= (end - start) as f64;
                if let Some(tail) = tail {
                    self.crossfade.arm_if_idle(tail);
                }
            }
        }
        written
    }

    /// The loop as `(loop-in, loop-out)`, if there is one with a length.
    fn looping(&self) -> Option<(i64, i64)> {
        self.loop_bounds
            .map(|bounds| (to_samples(bounds.start), to_samples(bounds.end)))
            .filter(|&(start, end)| end > start)
    }

    /// Moves a playhead at or past loop-out back into the loop by whole periods; true when it moved.
    fn carry_into_loop(&mut self, looping: Option<(i64, i64)>) -> bool {
        let Some((start, end)) = looping else {
            return false;
        };
        if self.position < end as f64 {
            return false;
        }
        let period = (end - start) as f64;
        self.position = start as f64 + (self.position - start as f64) % period;
        true
    }

    /// The key lock path over the stems. A buffer that starts inside the loop reads grains through it and wraps the
    /// playhead by whole periods after each render; the vinyl path's wrap tail is not used here.
    fn read_stretched(
        &mut self,
        stems: [&[f32]; STEM_COUNT],
        out: &mut [f32],
        ramp: Ramp,
        looping: Option<(i64, i64)>,
    ) -> usize {
        let out_frames = out.len() / 2;
        let pos = self.position;
        let (start, end) = looping.unwrap_or((0, 0));
        let in_loop = looping.is_some() && pos >= start as f64 && pos < end as f64;
        let mut grains = StemGrainSource::new(stems);
        grains.set_mix(StemMix {
            gains: self.gains,
            looping: in_loop,
            loop_start_frame: start / 2,
            loop_end_frame: end / 2,
            fade_frames: self.loop_fade_frames as i64,
        });

        let mut src_frame = pos / 2.0;
        let loop_end_frame = end as f64 / 2.0;
        let period_frames = (end - start) as f64 / 2.0;
        let mut written = 0;
        while written < out_frames {
            // Resume the buffer's ramp where the last render left it.
            let from = ramp.start + (ramp.end - ramp.start) * (written as f32 / out_frames as f32);
            let Some(rest) = out.get_mut(written * 2..out_frames * 2) else {
                break;
            };
            let produced = self
                .stretcher
                .render(&mut grains, rest, &mut src_frame, from, ramp.end);
            written += produced;

            let mut wrapped = false;
            while in_loop && src_frame >= loop_end_frame {
                src_frame -= period_frames;
                wrapped = true;
            }
            if produced == 0 && !wrapped {
                break;
            }
        }
        self.position = src_frame * 2.0;
        written
    }

    /// `ReadChunk`: fills up to `max_frames` of `out`, stopping at the end of the track or, when looping, at loop-out,
    /// and advances the position; the caller wraps or stops. The ramp is over the whole buffer of `ramp_frames`, of
    /// which this chunk starts at `ramp_offset`.
    #[allow(clippy::too_many_arguments)]
    fn read_chunk<K: AsRef<[f32]>>(
        &mut self,
        kernel: &SincKernel<K>,
        stems: [&[f32]; STEM_COUNT],
        out: &mut [f32],
        max_frames: usize,
        ramp: Ramp,
        ramp_offset: usize,
        ramp_frames: usize,
        looping: Option<(i64, i64)>,
    ) -> usize {
        let length = stems_length(stems, self.length) as i64;
        let pos = self.position;
        let max_src_frame = length / 2 - 2; // forward reads stop here

        if ramp.is_unity() {
            let ipos = (pos as i64) & !1; // align to a frame boundary
            // Loop-out wins over the end of the track while inside the loop; before loop-in the bounds are ignored
            // until the playhead arrives.
            let chunk_end = match looping {
                Some((start, end)) if ipos < end && ipos >= start => end.min(length),
                _ => length,
            };
            let frames = (max_frames as i64).min((chunk_end - ipos) / 2);
            if frames <= 0 {
                return 0;
            }
            let frames = frames as usize;
            let Some(dst) = out.get_mut(..frames * 2) else {
                return 0;
            };
            if !sum_stems(stems, self.gains, ipos as usize, dst) {
                return 0;
            }
            self.position = (ipos + frames as i64 * 2) as f64;
            return frames;
        }

        // Any other speed: the windowed-sinc read of the stem sum. Stop before the source crosses loop-out, so the
        // wrap happens at the right moment; taps just past loop-out read the track's natural continuation, which the
        // wrap crossfade also starts from.
        let mut src_frame = pos / 2.0;
        let boundary_frame = match looping {
            Some((start, end))
                if src_frame * 2.0 >= start as f64 && src_frame * 2.0 < end as f64 =>
            {
                end as f64 / 2.0
            }
            _ => max_src_frame as f64,
        };
        let mut grains = StemGrainSource::new(stems);
        grains.set_mix(StemMix {
            gains: self.gains,
            looping: false,
            loop_start_frame: 0,
            loop_end_frame: 0,
            fade_frames: 0,
        });
        let read = sinc_read(
            kernel,
            &mut self.work,
            &mut grains,
            out,
            max_frames,
            ramp.start,
            ramp.end,
            ramp_offset,
            ramp_frames,
            &mut src_frame,
            boundary_frame,
            max_src_frame,
        );
        self.position = src_frame * 2.0;
        read
    }
}

/// A sample count or index from across the boundary, held to what the arithmetic here works in.
fn to_samples(value: u64) -> i64 {
    i64::try_from(value).unwrap_or(i64::MAX)
}

/// The track's length, never more than the shortest stem lent.
fn stems_length(stems: [&[f32]; STEM_COUNT], length: i64) -> usize {
    let length = usize::try_from(length).unwrap_or(0);
    stems
        .iter()
        .fold(length, |least, stem| least.min(stem.len()))
}
