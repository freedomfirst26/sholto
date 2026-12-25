//! Sholto's sound engine: the only crate with `unsafe`, and only at the C interface and the sound card.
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
pub mod engine;
pub mod events;
pub mod fault;
pub mod queue;
#[deny(
    clippy::indexing_slicing,
    clippy::unwrap_used,
    clippy::expect_used,
    clippy::panic
)]
pub mod render;
pub mod state;
