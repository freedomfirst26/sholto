//! The maths functions the C# engine uses, from the same place .NET takes them: the system's maths library, through
//! `std`. The `libm` crate gives a different last bit in up to one input in seven
//! (docs/plans/rust-engine/findings/dotnet-arithmetic.md), so do not use it for anything named here.
//!
//! This is the only module that can name `std`; the rest of the crate still cannot reach an allocator.
extern crate std;

macro_rules! system_maths {
    ($($name:ident => $method:ident($($arg:ident),*) -> $float:ty;)*) => {
        $(pub fn $name(value: $float $(, $arg: $float)*) -> $float { value.$method($($arg),*) })*
    };
}

system_maths! {
    tanhf => tanh() -> f32;
    tanf => tan() -> f32;
    expf => exp() -> f32;
    logf => ln() -> f32;
    powf => powf(exponent) -> f32;
    sqrtf => sqrt() -> f32;
    sin => sin() -> f64;
    cos => cos() -> f64;
    tan => tan() -> f64;
    exp => exp() -> f64;
    log => ln() -> f64;
    pow => powf(exponent) -> f64;
    sqrt => sqrt() -> f64;
}

/// `MathF.Max`: a not-a-number on either side wins, unlike `f32::max`.
pub fn maxf(a: f32, b: f32) -> f32 {
    if a.is_nan() {
        a
    } else if b.is_nan() || b > a || (a == b && a.is_sign_negative()) {
        b
    } else {
        a
    }
}

/// `MathF.Min`: a not-a-number on either side wins, unlike `f32::min`.
pub fn minf(a: f32, b: f32) -> f32 {
    if a.is_nan() {
        a
    } else if b.is_nan() || b < a || (a == b && b.is_sign_negative()) {
        b
    } else {
        a
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    /// A few rows of the table measured on .NET.
    #[test]
    fn matches_dotnet_bit_for_bit() {
        assert_eq!(tanhf(0.5).to_bits(), 0x3EEC_9A9F);
        assert_eq!(tanf(0.5).to_bits(), 0x3F0B_DA7B);
        assert_eq!(expf(3.0).to_bits(), 0x41A0_AF2E);
        assert_eq!(logf(1e-7).to_bits(), 0xC180_F1DC);
    }

    #[test]
    fn a_not_a_number_wins_on_either_side() {
        assert!(maxf(1.0, f32::NAN).is_nan() && maxf(f32::NAN, 1.0).is_nan());
        assert!(minf(1.0, f32::NAN).is_nan() && minf(f32::NAN, 1.0).is_nan());
        assert_eq!((maxf(1.0, 2.0), minf(1.0, 2.0)), (2.0, 1.0));
        assert!(maxf(-0.0, 0.0).is_sign_positive() && minf(0.0, -0.0).is_sign_negative());
    }
}
