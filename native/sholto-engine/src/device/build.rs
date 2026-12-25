/// Compiles the vendored miniaudio with `cc`. Included by ../../build.rs; not a module of the library.
fn build_device() {
    println!("cargo::rerun-if-changed=src/device/build.rs");
}
