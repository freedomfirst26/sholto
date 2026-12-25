//! Include in a test file with `#[path = "../../test-harness/no_alloc.rs"] mod no_alloc;`. Run sound code inside
//! `run`: any allocation or free on this thread then aborts the test process.

#[global_allocator]
static GUARD: assert_no_alloc::AllocDisabler = assert_no_alloc::AllocDisabler;

pub fn run<T>(sound_code: impl FnOnce() -> T) -> T {
    assert_no_alloc::assert_no_alloc(sound_code)
}
