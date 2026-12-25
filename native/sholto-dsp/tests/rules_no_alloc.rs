//! The allocation check really does end the process, so the other tests that use it mean something.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use std::hint::black_box;
use std::process::Command;

const CHILD: &str = "SHOLTO_NO_ALLOC_CHILD";
const REACHED: &str = "about to allocate";
const SURVIVED: &str = "survived the allocation";

#[test]
fn allocating_inside_the_harness_aborts() {
    if std::env::var_os(CHILD).is_some() {
        println!("{REACHED}");
        no_alloc::run(|| black_box(Vec::<u8>::with_capacity(black_box(64))));
        println!("{SURVIVED}");
        return;
    }
    let child = Command::new(std::env::current_exe().unwrap())
        .args([
            "allocating_inside_the_harness_aborts",
            "--exact",
            "--nocapture",
        ])
        .env(CHILD, "1")
        .output()
        .unwrap();
    let said = String::from_utf8_lossy(&child.stdout);
    assert!(said.contains(REACHED), "the child never got there: {said}");
    assert!(
        !said.contains(SURVIVED),
        "the allocation was let through: {said}"
    );
    assert!(!child.status.success());
}

#[test]
fn sound_code_that_does_not_allocate_passes() {
    let mut buf = [1.0_f32; 64];
    no_alloc::run(|| sholto_dsp::fx::smooth::flush_denormals(&mut buf));
    assert_eq!(buf, [1.0; 64]);
}
