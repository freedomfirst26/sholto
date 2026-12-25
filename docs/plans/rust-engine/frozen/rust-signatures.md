# Rust signatures (frozen before wave 2)

The source under `native/sholto-dsp/src` **is** the signature list: every `pub` item there is frozen. Fill in bodies,
add private fields, private items and tests. Do not change or remove a `pub` item, and do not edit `lib.rs`,
`fx/mod.rs` or `traits.rs`. Need something else public? Ask the integrator. Stubs carry
`#![allow(dead_code)]`; remove it when the unit is ported.

## Who fills what

| Job | Files under `native/sholto-dsp/src` |
|---|---|
| W2-R1 | `resample/**`, `grain/**` |
| W2-R2 | `stretch/**` |
| W2-R3 | `source/**` |
| W2-R4 | `fx/stage.rs`, `fx/trim.rs`, `fx/eq.rs`, `fx/color_filter.rs`, `fx/smooth.rs` |
| W2-R5 | `fx/echo.rs`, `fx/roll.rs`, `fx/crush.rs`, `fx/trans.rs`, `fx/tempo.rs` |
| W2-R6 | `fx/reverb.rs`, `fx/flanger.rs`, `fx/sweep.rs` |
| W2-R7 | `bus/**`, `timing/**` |

`fx/smooth.rs` (smoothing, denormal flush, dB to gain) and `fx/tempo.rs` are already written, because other units call
them.

## The shared shapes

```rust
pub trait GrainSource { fn frame_count(&self) -> usize; fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]); }
pub trait Stretcher  { fn reset(&mut self);
                       fn render(&mut self, src: &mut dyn GrainSource, out: &mut [f32], position_frames: &mut f64,
                                 start_speed: f32, end_speed: f32) -> usize; }
pub trait Effect     { fn process(&mut self, buf: &mut [f32], channels: usize); fn reset_state(&mut self);
                       fn skip_at_mix_zero(&self) -> bool; }
pub fn sinc_read<K: AsRef<[f32]>, W: Samples>(kernel: &SincKernel<K>, work: &mut SincWork<W>,
    src: &mut dyn GrainSource, out: &mut [f32], max_frames: usize, start_speed: f32, end_speed: f32,
    ramp_offset: usize, ramp_frames: usize, src_frame: &mut f64, boundary_frame: f64, max_src_frame: i64) -> usize;
```

- **Working memory** is a generic `S: Samples` (`AsRef<[f32]> + AsMut<[f32]>`): pass `&mut [f32]` in a test, an owned
  boxed slice in the engine. Each unit has a `*_len` function; `new` returns `SetupError::MemoryTooSmall` below it.
  The plan's signature gained these type parameters and nothing else.
- **Track audio is never stored.** It is lent per call (`source::Audio`, the grain sources' constructors), so the engine
  holds no self-borrow. A slice is exactly the track's length, never a longer pooled buffer.
- **An effect has two halves.** a `*Control` type (`apply(param, value) -> Option<…Settings>`, `set_tempo`, `set_grid`,
  `reset`) may run on any thread; the effect's `set(settings)` hands the value to the sound half. `fx::EffectSettings` wraps any
  of them for an order. `MIX_PARAM_ID` (100) goes to `OutputStage::set_mix`, never to a control. A reset is the
  control's `reset()` (where it has one) plus `OutputStage::request_reset`.
- **Effect ids across the boundary** are `fx::EffectKind`'s numbers, in chain order.
- **The trans gate** takes `Trans::set_clock` before each `process`.
- **Loop tails:** `DeckSource::build_loop_tail` then `set_loop`, the C#'s order. Keep four tails in the pool handed to
  `new`; never overwrite the one a crossfade is reading.

## Copying .NET's arithmetic

- `Math.Round` rounds halves to even: use `libm::rint`, never `round`.
- `Math`/`MathF` functions (`Tanh`, `Tan`, `Exp`, `Log`, `Pow`, `Sin`, `Cos`, `Sqrt`): call `crate::maths`, which uses
  the same system library as .NET and matches it bit for bit. Never the `libm` crate for these. `libm` stays for
  `rint`, `ceil`, `floor` and `fabs`, which are exact.
- `MathF.Max`/`Min` return a not-a-number from either side: `maths::maxf`/`minf`, not `f32::max`/`min`.
- `Math.Clamp` passes a not-a-number through; `f32::clamp` does too, `max`/`min` chains do not.
- No `mul_add` (denied by `native/clippy.toml`).

## Tests

Integration tests go in `native/sholto-dsp/tests/<unit>_*.rs`. Dev-dependencies are already there: `serde_json` for the
vector index files and `assert_no_alloc` through `native/test-harness/no_alloc.rs`:

```rust
#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
// no_alloc::run(|| unit.process(&mut buf, 2));
```

## sholto-engine (W2-D, then wave 3)

`lib.rs` declares every module as a file that exists: `abi`, `queue`, `state`, `events`, `fault` (W2-D); `deck`,
`chain`, `engine`, `render`, `control/` (W3-N1); `device/` (W3-N2). `unsafe` is allowed in `abi` and `device` only.
`build.rs` includes `native/sholto-engine/build.rs` (W3-N2's place for compiling miniaudio with `cc`, already a
build-dependency) and is where W2-D runs `csbindgen`. `rtrb`, `libm` and the test crates are declared.
