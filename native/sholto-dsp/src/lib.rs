//! All of Sholto's per-sample sound code.
//!
//! There is no allocator, and no `std` outside `maths`: every unit is handed its working memory when it is built (anything that is
//! `AsRef`/`AsMut` of a slice, so a borrowed slice in a test and a boxed slice in the engine both work), and says how
//! much it needs through an associated `*_len` function.
//!
//! The signatures here are frozen (docs/plans/rust-engine/frozen/rust-signatures.md).
#![no_std]
#![forbid(unsafe_code)]
#![deny(
    clippy::indexing_slicing,
    clippy::unwrap_used,
    clippy::expect_used,
    clippy::panic,
    clippy::todo,
    clippy::unimplemented,
    clippy::unreachable
)]

#[cfg(test)]
extern crate std;

pub mod bus;
pub mod fx;
pub mod grain;
pub mod maths;
pub mod resample;
pub mod source;
pub mod stretch;
pub mod timing;
mod traits;

pub use traits::{Effect, GrainSource, Samples, SetupError, Stretcher};
