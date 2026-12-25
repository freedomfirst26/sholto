use crate::{Samples, SetupError};

/// `VarispeedOptions`, with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct VarispeedParams {
    pub max_speed: f64,
    pub sinc_taps: u32,
    pub sinc_phases: u32,
    pub sinc_cutoff: f64,
    pub sinc_kaiser_beta: f64,
}

impl Default for VarispeedParams {
    fn default() -> Self {
        Self {
            max_speed: 8.0,
            sinc_taps: 32,
            sinc_phases: 256,
            sinc_cutoff: 0.9,
            sinc_kaiser_beta: 9.0,
        }
    }
}

impl VarispeedParams {
    /// Weights per output frame at up to 1x: at least 8, rounded up to a multiple of 8.
    pub fn taps(&self) -> usize {
        ((self.sinc_taps as usize).saturating_add(7) / 8 * 8).max(8)
    }

    /// Tabulated fractional positions per source frame: at least 16.
    pub fn phases(&self) -> usize {
        (self.sinc_phases as usize).max(16)
    }
}

/// The kernel's tables, built once and shared read-only by every deck.
/// One block of memory holds, in order: rows ((phases + 1) * taps), row deltas (phases * taps), fine (taps * phases + 2).
pub struct SincKernel<S> {
    taps: usize,
    phases: usize,
    tables: S,
}

impl<S: AsRef<[f32]>> SincKernel<S> {
    /// Floats of memory [`SincKernel::new`] needs.
    pub fn table_len(params: &VarispeedParams) -> usize {
        let (taps, phases) = (params.taps(), params.phases());
        (phases + 1) * taps + phases * taps + taps * phases + 2
    }

    /// Computes the tables. Not for the sound thread.
    pub fn new(params: &VarispeedParams, mut tables: S) -> Result<Self, SetupError>
    where
        S: Samples,
    {
        if tables.as_mut().len() < Self::table_len(params) {
            return Err(SetupError::MemoryTooSmall);
        }
        // To port: the three tables of SincKernel.cs.
        Ok(Self {
            taps: params.taps(),
            phases: params.phases(),
            tables,
        })
    }

    pub fn taps(&self) -> usize {
        self.taps
    }

    pub fn phases(&self) -> usize {
        self.phases
    }

    /// (phases + 1) rows of taps weights, row-major.
    pub fn rows(&self) -> &[f32] {
        self.part(0, (self.phases + 1) * self.taps)
    }

    /// phases rows of differences to the next row, row-major.
    pub fn row_deltas(&self) -> &[f32] {
        self.part((self.phases + 1) * self.taps, self.phases * self.taps)
    }

    /// The kernel sampled every 1/phases frame, with a zero guard at the end.
    pub fn fine(&self) -> &[f32] {
        self.part(
            (2 * self.phases + 1) * self.taps,
            self.taps * self.phases + 2,
        )
    }

    fn part(&self, from: usize, len: usize) -> &[f32] {
        self.tables.as_ref().get(from..from + len).unwrap_or(&[])
    }
}
