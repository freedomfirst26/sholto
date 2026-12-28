# Sholto's Rust sound engine

The app's sound comes from here. Building the app needs no Rust: the built library is committed in `prebuilt/`, and CI
checks that these sources build to it ([developers](../docs/developers.md#changing-the-engine-the-committed-library)).
The tests compare with the earlier C# engine's output: unpack `tests/golden-corpus/vectors.zip` into
`tests/golden-corpus/vectors` first.

| Folder | What it is |
|---|---|
| `sholto-dsp` | All per-sample code. No allocator, no `unsafe`, `std` only for maths. |
| `sholto-engine` | The engine and its C interface; builds `libsholto_engine.so`. The only crate with `unsafe`. |
| `sholto-engine-cli` | Plays scenario scripts to WAV with no sound card and no .NET. |
| `test-harness` | The allocation check that tests include. |
| `vendor`, `probe` | miniaudio, and a stand-alone program that measures a PC's sound card (its own workspace). |

```bash
just native          # build your own library and build the app with it
just native-test     # format check, clippy and tests
```

The toolchain is named in `rust-toolchain.toml` at the root of the repository; CI fixes the exact release.

## Real-time rules, and what enforces each

| Rule | Enforced by |
|---|---|
| No allocation in sound code | `sholto-dsp` is `no_std` and never names `alloc`, so there is nothing to allocate with. Only its maths module reaches `std`, and CI fails on an allocating type or another `extern crate` anywhere in it. Engine code is run under `test-harness/no_alloc.rs`, which aborts the test process. |
| No locks, files or threads | `sholto-dsp` is `no_std` outside its maths module, so none exist there. For the engine's callback a RealtimeSanitizer job is planned; it is not in place yet. |
| No panics | Clippy denies indexing, `unwrap`, `expect`, `panic`, `todo` and `unreachable` in `sholto-dsp` and in the engine's render and device modules. The C interface catches what is left. |
| No call into .NET | The C interface takes no function pointers. |
| Same result on every machine | Maths functions come from the system library, as the earlier C# engine's did, through `sholto-dsp`'s `maths` module. No fused multiply-add: `clippy.toml` denies `mul_add`, and a test pins that the compiler does not fuse on its own. |
| `unsafe` only where needed | Forbidden in `sholto-dsp`; denied in `sholto-engine` outside its `abi` and `device` modules. |
| Permissive licences only | `cargo deny check` (`deny.toml`). |

Flush-to-zero on the sound thread, a bound on the time per block, and Miri come with the parts they check.

## Allocating does not compile

Adding this to any module of `sholto-dsp`:

```rust
pub fn leak() -> usize {
    Vec::<f32>::new().len()
}
```

gives:

```text
$ cargo check -p sholto-dsp
error[E0433]: cannot find type `Vec` in this scope
  --> sholto-dsp/src/bus/meter.rs:11:5
   |
11 |     Vec::<f32>::new().len()
   |     ^^^ use of undeclared type `Vec`

error: could not compile `sholto-dsp` (lib) due to 1 previous error
```
