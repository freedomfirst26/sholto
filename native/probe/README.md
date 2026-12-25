# sholto-rt-probe

Answers one question: can this PC run a sound callback at a small buffer, with no .NET involved? It plays silence
and records the time between callbacks.

## Build

The binary to hand out is built for glibc 2.31 (Ubuntu 20.04 and newer) with
[cargo-zigbuild](https://github.com/rust-cross/cargo-zigbuild), which needs Zig. From the repository root:

```bash
rustup target add x86_64-unknown-linux-gnu
cargo install --locked cargo-zigbuild
cargo zigbuild --manifest-path native/probe/Cargo.toml --release --locked --target x86_64-unknown-linux-gnu.2.31
```

The result is `native/probe/target/x86_64-unknown-linux-gnu/release/sholto-rt-probe`.

For a build that only has to run on the machine that made it, a C compiler is enough:

```bash
cargo build --manifest-path native/probe/Cargo.toml --release --locked
```

The result is `native/probe/target/release/sholto-rt-probe`. Unit tests: `cargo test --manifest-path
native/probe/Cargo.toml`.

## Run

Close Sholto first. To measure the controller as the app opens it:

```bash
./sholto-rt-probe --period-ms 5 --minutes 30 --device DDJ-FLX4 --channels 4 | tee ~/gate-e.log
```

Without `--device` it measures the system's default output, which may not be the controller. `--help` lists the
options. A wrong `--device` is an error that lists the device names.

The device is opened as 32-bit float, 48 kHz, 3 periods, trying PulseAudio (which PipeWire serves), then ALSA,
then JACK. The first lines say what the sound server gave and whether the thread became real-time. A run in which it
did not says nothing about what the PC can do.

## Reading the summary

The last line starts with `summary:`. Stopping the program early (Ctrl+C) prints none.

| Field | Meaning |
|---|---|
| `callbacks` | gaps counted; counting starts one second after the priority request |
| `late` | gaps longer than 3 periods |
| `gap p50`, `p99` | rounded up to the next 0.25 ms |
| `max` | the longest gap, exact |

The sound server may ask for several periods back to back and then wait, so gaps are not all one period long.

`csrc/shim.c` is the only code that sees miniaudio's structs (vendored in `../vendor/miniaudio`).
