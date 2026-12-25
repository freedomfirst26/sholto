//! Two jobs, each in its own place: the sound card's C code (src/device/build.rs) and the generated C# declarations.

include!("src/device/build.rs");

fn main() {
    println!("cargo::rerun-if-changed=build.rs");
    build_device();
    // Here: csbindgen writes NativeMethods.g.cs from src/abi.rs.
}
