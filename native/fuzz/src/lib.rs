//! Fuzzing of the C interface. [`decode`] turns bytes into calls, [`host`] makes them and checks what comes back, and
//! [`loans`] owns the lent buffers and poisons each one the moment the engine gives it back.
//!
//! `loans.rs` and `host.rs` are also compiled into the property tests of `sholto-engine` (`tests/prop_support`), so
//! they use nothing but `std`, `sholto_engine` and each other.

pub mod decode;
pub mod host;
pub mod loans;
