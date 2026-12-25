### 9.3 Frozen before wave 2

Set by wave 1, then frozen:
- **Rust signatures** in `sholto-dsp` (W1-C writes them as empty modules, one file per wave-2 unit, so no wave-2 package edits a shared file):
  ```rust
  pub trait GrainSource { fn frame_count(&self) -> usize; fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]); }
  pub trait Stretcher  { fn reset(&mut self);
                         fn render(&mut self, src: &mut dyn GrainSource, out: &mut [f32], position_frames: &mut f64, start_speed: f32, end_speed: f32) -> usize; }
  pub trait Effect     { fn process(&mut self, buf: &mut [f32], channels: usize); fn reset_state(&mut self); fn skip_at_mix_zero(&self) -> bool; }
  pub fn sinc_read(kernel: &SincKernel, work: &mut SincWork, src: &mut dyn GrainSource, out: &mut [f32], max_frames: usize,
                   start_speed: f32, end_speed: f32, ramp_offset: usize, ramp_frames: usize,
                   src_frame: &mut f64, boundary_frame: f64, max_src_frame: i64) -> usize;
  ```
  Every unit takes its working memory as slices handed in at construction (no allocator exists in this crate).
- **The scenario script format** (W1-B) and **the unit vector format** (W1-X).
- **The comparison levels** of section 6.1, with the lane-order finding from W1-B.

