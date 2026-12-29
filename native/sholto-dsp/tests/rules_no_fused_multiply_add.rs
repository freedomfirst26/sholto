//! The compiler must not turn a multiply and an add into one rounding: the C# engine rounds twice.

use std::hint::black_box;

#[test]
fn multiply_then_add_rounds_twice() {
    // x * x is 1 + 2^-11 + 2^-24, and the last term is lost when the product is rounded on its own.
    let x = black_box(1.0_f32 + 1.0 / 4096.0);
    let less = black_box(1.0_f32 + 1.0 / 2048.0);
    assert_eq!(x * x - less, 0.0);
}
