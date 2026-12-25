//! `compare a.wav b.wav`: where two renders first differ, and by how much at most.

use std::fmt;
use std::path::Path;

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Difference {
    pub sample: usize,
    pub a: f32,
    pub b: f32,
}

#[derive(Debug, PartialEq)]
pub struct Report {
    pub channels: u16,
    pub samples: usize,
    /// Samples further apart than the tolerance.
    pub differing: usize,
    pub first: Option<Difference>,
    pub largest: Option<Difference>,
}

impl Report {
    pub fn matches(&self) -> bool {
        self.differing == 0
    }
}

impl fmt::Display for Report {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        if self.matches() {
            return write!(f, "match: {} samples", self.samples);
        }
        write!(f, "{} of {} samples differ", self.differing, self.samples)?;
        let channels = usize::from(self.channels.max(1));
        for (label, difference) in [("first", self.first), ("largest", self.largest)] {
            if let Some(d) = difference {
                write!(
                    f,
                    "\n{label}: sample {} (frame {}, channel {}): {} against {}, apart {}",
                    d.sample,
                    d.sample / channels,
                    d.sample % channels + 1,
                    d.a,
                    d.b,
                    apart(d.a, d.b)
                )?;
            }
        }
        Ok(())
    }
}

/// Infinite when only one side is a not-a-number, or the infinities differ.
fn apart(a: f32, b: f32) -> f64 {
    if a == b || (a.is_nan() && b.is_nan()) {
        return 0.0;
    }
    let distance = (f64::from(a) - f64::from(b)).abs();
    if distance.is_nan() {
        f64::INFINITY
    } else {
        distance
    }
}

pub fn samples(channels: u16, a: &[f32], b: &[f32], tolerance: f64) -> Report {
    let mut report = Report {
        channels,
        samples: a.len(),
        differing: 0,
        first: None,
        largest: None,
    };
    let mut worst = 0.0;
    for (sample, (&a, &b)) in a.iter().zip(b).enumerate() {
        let distance = apart(a, b);
        if distance <= tolerance {
            continue;
        }
        let difference = Difference { sample, a, b };
        report.differing += 1;
        report.first.get_or_insert(difference);
        if distance > worst {
            worst = distance;
            report.largest = Some(difference);
        }
    }
    report
}

fn read(path: &Path) -> Result<(hound::WavSpec, Vec<f32>), String> {
    let named = |error: hound::Error| format!("{}: {error}", path.display());
    let mut reader = hound::WavReader::open(path).map_err(named)?;
    let spec = reader.spec();
    let samples = reader
        .samples::<f32>()
        .collect::<Result<Vec<_>, _>>()
        .map_err(named)?;
    Ok((spec, samples))
}

pub fn files(a: &Path, b: &Path, tolerance: f64) -> Result<Report, String> {
    let ((spec_a, a), (spec_b, b)) = (read(a)?, read(b)?);
    let shape = |spec: hound::WavSpec, len: usize| (spec.sample_rate, spec.channels, len);
    let (left, right) = (shape(spec_a, a.len()), shape(spec_b, b.len()));
    if left != right {
        return Err(format!(
            "different shapes (rate, channels, samples): {left:?} against {right:?}"
        ));
    }
    Ok(samples(spec_a.channels, &a, &b, tolerance))
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_first_and_the_largest_difference_are_reported() {
        let report = samples(2, &[0.0, 1.0, 2.0, 3.0], &[0.0, 1.5, 2.0, 5.0], 0.0);
        assert_eq!(report.differing, 2);
        assert_eq!(report.first.map(|d| d.sample), Some(1));
        assert_eq!(report.largest.map(|d| d.sample), Some(3));
        assert!(!report.matches());
    }

    #[test]
    fn differences_within_the_tolerance_match() {
        assert!(samples(2, &[1.0, f32::NAN], &[1.00001, f32::NAN], 1e-4).matches());
        assert!(!samples(2, &[1.0], &[f32::NAN], 1e9).matches());
    }
}
