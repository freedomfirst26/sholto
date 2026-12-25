//! The recording tap: twins of `Recording/CueOutputRouterTapTests.cs`, `MasterRecordingEndToEndTests.cs`,
//! `MixRecorderTests.cs` and `StereoSampleRingTests.cs`. (The four-channel case of the ring is
//! `abi_queue.rs::the_tap_copies_the_first_two_channels_whole_buffers_only`.)

mod engine_support;
mod parity_support;

use engine_support::*;
use parity_support::*;
use sholto_engine::events::{TapReader, tap_channel};

const FRAMES: usize = 64;

/// One deck on a constant 0.5, playing, with the tap armed.
fn constant_deck(gain: f32, cue: bool) -> Engine {
    let mut engine = Engine::with(transparent());
    engine.load(0, flat(RATE, 0.5));
    engine.gain(0, gain);
    if cue {
        set_cue(&engine, 0);
    }
    engine.play(0, true);
    tap_arm(&engine, true);
    engine
}

#[test]
fn the_tap_is_handed_the_mixed_master() {
    let engine = constant_deck(1.0, false);
    engine.render_into(&mut [0.0; FRAMES * 4], 4);
    assert_eq!(tap_read(&engine, FRAMES * 2), vec![0.5; FRAMES * 2]);
}

#[test]
fn the_tap_hears_the_post_fader_master_not_the_cue() {
    let engine = constant_deck(0.0, true);
    let mut out = [0.0; FRAMES * 4];
    engine.render_into(&mut out, 4);

    for frame in out.chunks_exact(4) {
        assert_eq!(frame[..3], [0.0, 0.0, 0.5]);
    }
    assert_eq!(tap_read(&engine, FRAMES * 2), vec![0.0; FRAMES * 2]);
}

#[test]
fn an_armed_tap_takes_every_buffer_with_no_deck_loaded() {
    let engine = Engine::new();
    set_master_cue(&engine, true);
    tap_arm(&engine, true);
    engine.render_into(&mut [0.0; FRAMES * 4], 4);
    assert_eq!(tap_read(&engine, FRAMES * 2).len(), FRAMES * 2);
}

#[test]
fn a_tap_that_is_not_armed_records_nothing_and_the_mix_is_the_same() {
    let mut engine = Engine::with(transparent());
    engine.load(0, flat(RATE, 0.5));
    engine.play(0, true);
    assert_eq!(engine.render(FRAMES), vec![0.5; FRAMES * 2]);
    assert!(tap_read(&engine, FRAMES).is_empty());
    assert_eq!(engine.engine_state().tap_captured_frames, 0);
}

#[test]
fn the_recording_is_the_master_on_channels_1_and_2_sample_for_sample() {
    const BUFFER: usize = 960;
    const BUFFERS: usize = 30;
    for channels in [2_usize, 4] {
        let mut engine = Engine::with(transparent());
        let ramp = (0..RATE * 2).map(|i| (i % 100_000) as f32 * 1e-5).collect();
        engine.load(0, leak(ramp));
        set_cue(&engine, 0);
        engine.play(0, true);
        tap_arm(&engine, true);

        let out = render_blocks(&engine, channels, BUFFER * BUFFERS, BUFFER);

        let master: Vec<f32> = out
            .chunks_exact(channels)
            .flat_map(|frame| [frame[0], frame[1]])
            .collect();
        let recorded = tap_read(&engine, BUFFER * BUFFERS * 2);
        assert_eq!(recorded.len(), BUFFER * BUFFERS * 2, "{channels} channels");
        assert!(recorded == master, "{channels} channels");
        assert_eq!(engine.engine_state().tap_dropped_frames, 0);
    }
}

fn read(reader: &mut TapReader, frames: usize) -> Vec<f32> {
    let mut samples = Vec::new();
    reader.read(frames, |_, s| samples.push(s));
    samples
}

#[test]
fn a_disarmed_tap_captures_nothing() {
    let (mut writer, reader) = tap_channel(4);
    writer.set_armed(true);
    writer.set_armed(false);
    writer.write(&[1.0, 2.0, 3.0, 4.0], 2);
    assert_eq!((writer.captured_frames(), writer.dropped_frames()), (0, 0));
    assert_eq!(reader.available_frames(), 0);
}

#[test]
fn an_armed_tap_counts_what_it_captured_and_dropped() {
    let (mut writer, _reader) = tap_channel(2);
    writer.set_armed(true);
    writer.write(&[1.0, 2.0, 3.0, 4.0], 2);
    writer.write(&[5.0, 6.0, 7.0, 8.0], 2);
    assert_eq!((writer.captured_frames(), writer.dropped_frames()), (2, 2));
}

#[test]
fn the_frames_of_a_four_channel_buffer_are_counted_once() {
    let (mut writer, _reader) = tap_channel(8);
    writer.set_armed(true);
    writer.write(&[1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0], 4);
    assert_eq!(writer.captured_frames(), 2);
}

#[test]
fn arming_again_starts_the_counts_at_zero() {
    let (mut writer, _reader) = tap_channel(2);
    writer.set_armed(true);
    writer.write(&[1.0, 2.0, 3.0, 4.0], 2);
    writer.write(&[5.0, 6.0, 7.0, 8.0], 2);
    writer.set_armed(true);
    assert_eq!((writer.captured_frames(), writer.dropped_frames()), (0, 0));
}

#[test]
fn a_two_channel_buffer_passes_through_the_ring() {
    let (mut writer, mut reader) = tap_channel(8);
    writer.set_armed(true);
    writer.write(&[1.0, 2.0, 3.0, 4.0, 5.0, 6.0], 2);
    assert_eq!(reader.available_frames(), 3);
    assert_eq!(read(&mut reader, 3), [1.0, 2.0, 3.0, 4.0, 5.0, 6.0]);
    assert_eq!(reader.available_frames(), 0);
}

#[test]
fn a_full_ring_refuses_the_whole_buffer_and_keeps_what_it_has() {
    let (mut writer, mut reader) = tap_channel(2);
    writer.set_armed(true);
    writer.write(&[1.0, 2.0, 3.0, 4.0], 2);
    writer.write(&[9.0, 9.0], 2);
    assert_eq!(writer.dropped_frames(), 1);
    assert_eq!(read(&mut reader, 3), [1.0, 2.0, 3.0, 4.0]);
}

#[test]
fn the_ring_wraps_around() {
    let (mut writer, mut reader) = tap_channel(4);
    writer.set_armed(true);
    writer.write(&[1.0, 2.0, 3.0, 4.0, 5.0, 6.0], 2);
    assert_eq!(read(&mut reader, 3).len(), 6);
    writer.write(&[7.0, 8.0, 9.0, 10.0, 11.0, 12.0], 2);
    assert_eq!(read(&mut reader, 3), [7.0, 8.0, 9.0, 10.0, 11.0, 12.0]);
}

/// The C# destination holds three floats, so one whole frame.
#[test]
fn a_read_stops_at_whole_frames() {
    let (mut writer, mut reader) = tap_channel(4);
    writer.set_armed(true);
    writer.write(&[1.0, 2.0, 3.0, 4.0, 5.0, 6.0], 2);
    assert_eq!(read(&mut reader, 1).len(), 2);
    assert_eq!(reader.available_frames(), 2);
}
