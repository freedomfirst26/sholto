//! `Sholto.App.Dsp`: `SmoothingExtensions.cs`, `DenormalExtensions.cs` and `DecibelExtensions.cs`.

pub const SNAP_EPSILON: f32 = 1e-6;
pub const FLUSH_BELOW: f32 = 1e-20;

/// One-pole step toward `target` that lands exactly on it.
pub fn smooth_toward(current: f32, target: f32, alpha: f32) -> f32 {
    let next = current + (target - current) * alpha;
    if next == current || libm::fabsf(target - next) < SNAP_EPSILON {
        target
    } else {
        next
    }
}

pub fn flush_denormal(value: f32) -> f32 {
    if libm::fabsf(value) < FLUSH_BELOW {
        0.0
    } else {
        value
    }
}

pub fn flush_denormals(state: &mut [f32]) {
    for value in state {
        *value = flush_denormal(*value);
    }
}

pub fn db_to_gain(db: f64) -> f64 {
    crate::maths::pow(10.0, db / 20.0)
}
