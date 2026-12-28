fn main() {
    println!("cargo:rerun-if-changed=csrc/shim.c");
    println!("cargo:rerun-if-changed=../vendor/miniaudio/miniaudio.h");

    cc::Build::new()
        .file("csrc/shim.c")
        .include("../vendor/miniaudio")
        .compile("sholto_probe_shim");

    // miniaudio loads PulseAudio, ALSA and JACK at run time, so their libraries are not linked.
    for lib in ["dl", "pthread", "m"] {
        println!("cargo:rustc-link-lib={lib}");
    }
}
