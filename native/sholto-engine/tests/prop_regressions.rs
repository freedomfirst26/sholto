//! Call sequences found to break a rule, each kept as a test.

mod prop_support;

use sholto_engine::abi::*;

use prop_support::host::{Audio, Host, Op, Rules};

fn host() -> Host {
    Host::new(sh_engine_config::default(), Rules::default()).expect("the default config")
}

/// An endless (or enormous, above about 1e23) tempo makes the flanger's sweep phase so large that its read index
/// saturates, and the next index overflows: a panic where overflow is checked, so the engine faults.
#[test]
fn an_endless_tempo_does_not_fault_the_flanger() {
    let mut host = host();
    host.apply(&Op::EffectTempo {
        deck: 0,
        bpm: f64::INFINITY,
    });
    host.apply(&Op::EffectParam {
        deck: 0,
        effect: 7,
        param: 0,
        value: 1.0,
    });
    host.apply(&Op::Render {
        frames: 16,
        channels: 2,
    });
}

/// A call that fails changes nothing: arming again while the order ring is full must keep what was recorded.
#[test]
fn a_refused_arm_keeps_the_recording() {
    let mut engine = std::ptr::null_mut();
    let config = sh_engine_config::default();
    // SAFETY: both pointers are to live locals.
    assert_eq!(unsafe { sh_engine_create(&config, &mut engine) }, SH_OK);
    let mut out = [0.0_f32; 128];
    let none = std::ptr::null_mut();
    // SAFETY: a live handle, room for 64 stereo frames, and one destroy at the end.
    unsafe {
        assert_eq!(sh_tap_arm(engine, 1, none), SH_OK);
        assert_eq!(sh_render(engine, out.as_mut_ptr(), 64, 2), SH_OK);
        while sh_deck_play(engine, 0, 0, none) == SH_OK {}
        assert_eq!(sh_tap_arm(engine, 1, none), SH_ERR_QUEUE_FULL);
        let mut frames = 0;
        assert_eq!(
            sh_tap_read(engine, out.as_mut_ptr(), 64, &mut frames),
            SH_OK
        );
        sh_engine_destroy(engine);
        assert_eq!(frames, 64);
    }
}

/// Lending stops at the limit, a release not yet polled counts, and polling makes room again.
#[test]
fn releases_polled_late_hold_their_places() {
    let mut host = host();
    let audio = Audio {
        frames: 32,
        amplitude: 0.5,
    };
    for _ in 0..SH_MAX_BORROWED_BUFFERS + 8 {
        host.apply(&Op::Load { deck: 0, audio });
        host.apply(&Op::Play { deck: 0, on: true });
        host.apply(&Op::Render {
            frames: 16,
            channels: 2,
        });
    }
    assert_eq!(host.outstanding_loans(), SH_MAX_BORROWED_BUFFERS as usize);
    host.apply(&Op::Poll { capacity: 1024 });
    host.apply(&Op::Load { deck: 0, audio });
    host.finish();
}

/// A full ring refuses and lends nothing.
#[test]
fn a_full_queue_keeps_no_buffer() {
    let mut host = host();
    host.apply(&Op::Flood {
        count: 4200,
        deck: 0,
    });
    host.apply(&Op::Load {
        deck: 0,
        audio: Audio {
            frames: 32,
            amplitude: 0.5,
        },
    });
    assert_eq!(host.outstanding_loans(), 0);
    assert!(host.stats.queue_full > 0);
    host.finish();
}
