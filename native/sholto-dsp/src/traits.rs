/// A unit's working memory: a `&mut [f32]`, or anything the engine owns that lends one.
pub trait Samples: AsRef<[f32]> + AsMut<[f32]> {}

impl<T: AsRef<[f32]> + AsMut<[f32]> + ?Sized> Samples for T {}

/// Why a unit could not be built. Only construction can fail.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum SetupError {
    /// A tunable is outside what the unit can work with.
    BadParameter,
    /// The working memory handed in is shorter than the unit's `*_len` function says.
    MemoryTooSmall,
}

/// Random-access interleaved stereo audio: one track buffer, or the stems summed on the fly.
pub trait GrainSource {
    /// Length of the source in stereo frames.
    fn frame_count(&self) -> usize;

    /// Fills `dst` with the interleaved frames from `start_frame`. Frames outside the source are silence.
    fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]);
}

/// Changes tempo without changing pitch.
pub trait Stretcher {
    /// Forgets the last grain: the next render starts afresh.
    fn reset(&mut self);

    /// Fills interleaved `out` from `position_frames`, ramping the speed across it, and advances the position.
    /// Returns the frames written.
    fn render(
        &mut self,
        src: &mut dyn GrainSource,
        out: &mut [f32],
        position_frames: &mut f64,
        start_speed: f32,
        end_speed: f32,
    ) -> usize;
}

/// The sound half of one deck effect. The wet/dry mix and the reset fade are [`crate::fx::stage::OutputStage`]'s.
pub trait Effect {
    /// Processes interleaved `buf` in place.
    fn process(&mut self, buf: &mut [f32], channels: usize);

    /// Drops all signal state (delay lines, filter integrators).
    fn reset_state(&mut self);

    /// True when the effect may be skipped altogether while its mix is zero.
    fn skip_at_mix_zero(&self) -> bool;
}
