//! The part of `Decks/LoopOptionsTests.cs` that the Rust copy holds: the seam's fade. Snap mode and the shortest loop are
//! decided in C#.

use sholto_dsp::source::SourceParams;

#[test]
fn the_loop_seam_fades_over_256_frames() {
    assert_eq!(SourceParams::default().loop_fade_frames(), 256);
}
