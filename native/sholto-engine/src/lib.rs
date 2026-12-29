//! Sholto's sound engine: the only crate with `unsafe`, and only at the C interface and the sound card.
//!
//! Who runs what: the *host* side is every exported function, on any thread but the sound thread. The *sound* side
//! ([`sound::SoundSide`]) is owned by exactly one thread at a time (the device callback, a caller of `sh_render`, or the
//! test loop's thread)
//! and reaches the host only through the order, event and tap rings and the atomic state blocks.
#![deny(unsafe_code)]

#[allow(unsafe_code)]
pub mod abi;
pub mod chain;
pub mod control;
pub mod deck;
#[allow(unsafe_code)]
#[deny(
    clippy::indexing_slicing,
    clippy::unwrap_used,
    clippy::expect_used,
    clippy::panic
)]
pub mod device;
pub mod device_hooks;
pub mod engine;
pub mod engine_hooks;
#[deny(
    clippy::indexing_slicing,
    clippy::unwrap_used,
    clippy::expect_used,
    clippy::panic
)]
pub mod events;
pub mod fault;
#[deny(
    clippy::indexing_slicing,
    clippy::unwrap_used,
    clippy::expect_used,
    clippy::panic
)]
pub mod queue;
#[deny(
    clippy::indexing_slicing,
    clippy::unwrap_used,
    clippy::expect_used,
    clippy::panic
)]
pub mod render;
#[deny(
    clippy::indexing_slicing,
    clippy::unwrap_used,
    clippy::expect_used,
    clippy::panic
)]
pub mod sound;
pub mod state;
#[deny(
    clippy::indexing_slicing,
    clippy::unwrap_used,
    clippy::expect_used,
    clippy::panic
)]
pub mod test_loop;
