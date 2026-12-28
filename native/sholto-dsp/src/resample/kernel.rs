use crate::{Samples, SetupError, maths};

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

/// The C# clamps the cutoff to this range.
const MIN_CUTOFF: f64 = 0.1;
const MAX_CUTOFF: f64 = 1.0;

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
        let (taps, phases) = (params.taps(), params.phases());
        let block = tables
            .as_mut()
            .get_mut(..Self::table_len(params))
            .ok_or(SetupError::MemoryTooSmall)?;
        // The memory may arrive dirty: the C#'s arrays start at zero, and the fine table's guard relies on it.
        block.fill(0.0);
        let (rows, rest) = block
            .split_at_mut_checked((phases + 1) * taps)
            .ok_or(SetupError::MemoryTooSmall)?;
        let (row_deltas, fine) = rest
            .split_at_mut_checked(phases * taps)
            .ok_or(SetupError::MemoryTooSmall)?;
        Window::new(params).fill(rows, row_deltas, fine, taps, phases);
        Ok(Self {
            taps,
            phases,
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

/// The windowed sinc the tables are sampled from. All in f64, in the C#'s order of operations.
struct Window {
    cutoff: f64,
    beta: f64,
    half: usize,
}

impl Window {
    fn new(params: &VarispeedParams) -> Self {
        let beta = params.sinc_kaiser_beta;
        Self {
            // Like Math.Clamp, f64::clamp passes a not-a-number through.
            cutoff: params.sinc_cutoff.clamp(MIN_CUTOFF, MAX_CUTOFF),
            // Math.Max(0.0, beta): a not-a-number stays one, and -0.0 becomes 0.0.
            beta: if beta.is_nan() || beta > 0.0 {
                beta
            } else {
                0.0
            },
            half: params.taps() / 2,
        }
    }

    fn fill(
        &self,
        rows: &mut [f32],
        row_deltas: &mut [f32],
        fine: &mut [f32],
        taps: usize,
        phases: usize,
    ) {
        let half = self.half as f64;
        // The last element is the zero guard and is left alone.
        for (j, value) in fine.iter_mut().take(taps * phases + 1).enumerate() {
            *value = self.h(j as f64 / phases as f64 - half) as f32;
        }

        for (p, row) in rows.chunks_exact_mut(taps).enumerate() {
            let weight = |k: usize| {
                let from_first = (k as i64 - self.half as i64 + 1) as f64;
                self.h(from_first - p as f64 / phases as f64)
            };
            // The C# keeps the row in a double[]. There is no allocator here, so each weight is computed twice; the
            // function is pure, so the second pass gives the same bits.
            let mut sum = 0.0;
            for k in 0..taps {
                sum += weight(k);
            }
            for (k, value) in row.iter_mut().enumerate() {
                *value = (weight(k) / sum) as f32;
            }
        }

        let next_rows = rows.iter().skip(taps);
        for ((delta, next), this) in row_deltas.iter_mut().zip(next_rows).zip(rows.iter()) {
            *delta = next - this;
        }
    }

    /// The windowed sinc at `d` source frames from the read position.
    fn h(&self, d: f64) -> f64 {
        let r = d / self.half as f64;
        if r <= -1.0 || r >= 1.0 {
            return 0.0;
        }
        let x = core::f64::consts::PI * self.cutoff * d;
        let sinc = if libm::fabs(x) < 1e-12 {
            1.0
        } else {
            maths::sin(x) / x
        };
        let window = bessel_i0(self.beta * maths::sqrt(1.0 - r * r)) / bessel_i0(self.beta);
        self.cutoff * sinc * window
    }
}

/// Zeroth-order modified Bessel function of the first kind (power series).
fn bessel_i0(x: f64) -> f64 {
    let mut sum = 1.0;
    let mut term = 1.0;
    let quarter = x * x / 4.0;
    for k in 1..64_u32 {
        term *= quarter / (f64::from(k) * f64::from(k));
        sum += term;
        if term < sum * 1e-17 {
            break;
        }
    }
    sum
}
