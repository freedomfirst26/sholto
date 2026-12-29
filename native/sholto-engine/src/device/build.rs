/// Compiles the sound card's C shim and the vendored miniaudio with `cc`. Included by ../../build.rs; not a module of
/// the library.
fn build_device() {
    for path in [
        "src/device/build.rs",
        "src/device/shim.c",
        "../vendor/miniaudio/miniaudio.h",
    ] {
        println!("cargo::rerun-if-changed={path}");
    }

    cc::Build::new()
        .file("src/device/shim.c")
        .include("../vendor/miniaudio")
        // The C# engine's own copy of miniaudio lives in the same process; ours must not answer for its symbols.
        .flag("-fvisibility=hidden")
        .compile("sholto_device_shim");

    // miniaudio loads PulseAudio, ALSA and JACK at run time, so their libraries are not linked.
    for lib in ["dl", "pthread", "m"] {
        println!("cargo::rustc-link-lib={lib}");
    }
}
