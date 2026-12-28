# Rust signatures of sholto-dsp

The source under `native/sholto-dsp/src` is the signature list. This page says how the shapes fit together.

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

`unsafe` is allowed in `sholto-engine`'s `abi` and `device` modules only.
