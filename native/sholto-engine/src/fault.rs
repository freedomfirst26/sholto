//! Panic guard and last-error text. No panic crosses into C.

use std::any::Any;
use std::cell::RefCell;
use std::ffi::c_char;
use std::panic::{AssertUnwindSafe, catch_unwind};

use crate::abi::SH_ERR_PANIC;

const CAPACITY: usize = 512;

thread_local! {
    /// Nul-terminated. Its address is what `sh_last_error` hands out.
    static LAST_ERROR: RefCell<[u8; CAPACITY]> = const { RefCell::new([0; CAPACITY]) };
}

/// Stores the calling thread's error text and returns `code`.
pub fn fail(code: i32, text: &str) -> i32 {
    LAST_ERROR.with(|cell| {
        let mut buffer = cell.borrow_mut();
        let len = text.len().min(CAPACITY - 1);
        for (to, from) in buffer.iter_mut().zip(text.bytes().take(len).chain([0])) {
            *to = from;
        }
    });
    code
}

/// The calling thread's error text: nul-terminated, empty before the first error, rewritten by the next one.
pub fn last_error_ptr() -> *const c_char {
    LAST_ERROR.with(|cell| cell.as_ptr().cast_const().cast())
}

/// The text of a panic, without allocating.
pub fn panic_text(payload: &(dyn Any + Send)) -> &str {
    payload
        .downcast_ref::<&str>()
        .copied()
        .or_else(|| payload.downcast_ref::<String>().map(String::as_str))
        .unwrap_or("panic with no text")
}

/// Runs an exported function's body. A panic gives `fallback` and leaves its text in the last error.
pub fn guard_or<T>(fallback: T, body: impl FnOnce() -> T) -> T {
    match catch_unwind(AssertUnwindSafe(body)) {
        Ok(value) => value,
        Err(payload) => {
            fail(SH_ERR_PANIC, panic_text(payload.as_ref()));
            fallback
        }
    }
}

/// [`guard_or`] for the functions that return a status.
pub fn guard(body: impl FnOnce() -> i32) -> i32 {
    guard_or(SH_ERR_PANIC, body)
}
