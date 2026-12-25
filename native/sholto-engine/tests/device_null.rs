//! The sound card code against miniaudio's null backend, and the callbacks called by hand.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use std::sync::Arc;
use std::sync::atomic::{AtomicU64, Ordering};
use std::time::{Duration, Instant};

use sholto_engine::abi::{SH_ERR_DEVICE, sh_device_config, sh_engine_config};
use sholto_engine::device::DirectCallback;
use sholto_engine::device_hooks::DeviceHooks;
use sholto_engine::engine_hooks::EngineCore;
use sholto_engine::events::{event_channel, tap_channel};
use sholto_engine::queue;
use sholto_engine::sound::{SoundIo, SoundSide};
use sholto_engine::state::Shared;

/// Flush-to-zero and denormals-are-zero.
const DENORMALS_OFF: u32 = 0x8000 | 0x0040;

/// A sound side as `sh_engine_create` makes one, with the ends the host would keep.
struct Rig {
    shared: Arc<Shared>,
    _orders: queue::OrderWriter,
    _events: sholto_engine::events::EventReader,
    _tap: sholto_engine::events::TapReader,
}

fn rig() -> (Rig, Box<SoundSide>) {
    let config = sh_engine_config::default();
    let (shared, state) = Shared::new(2, 0.25, 200, 400).expect("the default histograms");
    let (writer, orders) = queue::channel(queue::ORDER_CAPACITY);
    let (events, event_reader) = event_channel();
    let (tap, tap_reader) = tap_channel(4800);
    let core = EngineCore::new(&config).expect("the default config");
    let io = SoundIo {
        orders,
        events,
        tap,
        state,
    };
    let rig = Rig {
        shared,
        _orders: writer,
        _events: event_reader,
        _tap: tap_reader,
    };
    (rig, Box::new(SoundSide::new(core, io)))
}

impl Rig {
    /// One field of the engine's block, read as the host reads it.
    fn field(&self, pick: fn(*const sholto_engine::abi::sh_engine_state) -> *const u64) -> u64 {
        let pointer = pick(self.shared.engine_state_ptr()).cast_mut();
        // SAFETY: an aligned u64 inside a block that lives as long as `shared`, written atomically.
        unsafe { AtomicU64::from_ptr(pointer) }.load(Ordering::Acquire)
    }

    fn callbacks(&self) -> u64 {
        // SAFETY: only an address is taken.
        self.field(|state| unsafe { &raw const (*state).callbacks })
    }

    fn thread_id(&self) -> u64 {
        // SAFETY: only an address is taken.
        self.field(|state| unsafe { &raw const (*state).audio_thread_id })
    }

    fn stamp_sequence(&self) -> u64 {
        // SAFETY: only an address is taken.
        self.field(|state| unsafe { &raw const (*state).stamp_sequence })
    }

    fn wait_for_callbacks(&self, at_least: u64) {
        let deadline = Instant::now() + Duration::from_secs(5);
        while self.callbacks() < at_least {
            assert!(Instant::now() < deadline, "the device is not calling");
            std::thread::sleep(Duration::from_millis(5));
        }
    }
}

fn config(channels: u32, name: &str) -> sh_device_config {
    let mut bytes = [0; 256];
    bytes[..name.len()].copy_from_slice(name.as_bytes());
    sh_device_config {
        struct_size: size_of::<sh_device_config>() as u32,
        name: bytes,
        channels,
        period_ms: 5,
        periods: 3,
    }
}

fn start(hooks: &mut DeviceHooks, config: &sh_device_config, sound: Box<SoundSide>) {
    if let Err((_, (_, text))) = hooks.start(config, sound) {
        panic!("the null device did not start: {text}");
    }
}

#[test]
fn the_null_device_is_listed_as_default() {
    let devices = DeviceHooks::with_null_backend().list().expect("listed");
    assert_eq!(devices.len(), 1);
    assert!(devices[0].name.starts_with(b"NULL Playback Device\0"));
    assert_eq!(devices[0].is_default, 1);
}

#[test]
fn the_device_thread_renders_and_stop_waits_for_it() {
    for (channels, name) in [(2, ""), (4, "NULL Playback Device")] {
        let (rig, sound) = rig();
        let mut hooks = DeviceHooks::with_null_backend();
        start(&mut hooks, &config(channels, name), sound);
        rig.wait_for_callbacks(3);
        assert_ne!(rig.thread_id(), 0, "{channels} channels");
        assert!(hooks.stop().is_some());
        let after = rig.callbacks();
        assert_eq!(rig.stamp_sequence() % 2, 0, "no buffer is half done");
        std::thread::sleep(Duration::from_millis(50));
        assert_eq!(rig.callbacks(), after, "nothing renders after stop");
        assert!(!rig.shared.take_device_lost(), "a stop is not a loss");
        assert!(hooks.stop().is_none());
    }
}

#[test]
fn it_starts_again_after_a_stop_from_another_thread() {
    let (rig, sound) = rig();
    let mut hooks = DeviceHooks::with_null_backend();
    start(&mut hooks, &config(2, ""), sound);
    rig.wait_for_callbacks(1);
    let (mut hooks, sound) = std::thread::spawn(move || {
        let sound = hooks.stop().expect("it was running");
        (hooks, sound)
    })
    .join()
    .expect("the stopping thread");
    let before = rig.callbacks();
    start(&mut hooks, &config(4, ""), sound);
    rig.wait_for_callbacks(before + 3);
    assert_ne!(rig.thread_id(), 0);
    drop(hooks);
}

#[test]
fn a_failed_start_gives_the_sound_side_back() {
    let (rig, sound) = rig();
    let mut hooks = DeviceHooks::with_null_backend();
    let Err((mut sound, (code, text))) = hooks.start(&config(2, "not there"), sound) else {
        panic!("a device that does not exist started");
    };
    assert_eq!(code, SH_ERR_DEVICE);
    assert!(text.contains("not there"), "{text}");
    assert!(hooks.stop().is_none());
    sound.render(&mut [0.0; 32], 2);
    assert_eq!(rig.callbacks(), 1);
}

#[test]
fn a_panic_on_the_device_thread_faults_and_stop_still_works() {
    let (rig, sound) = rig();
    let mut hooks = DeviceHooks::with_null_backend();
    start(&mut hooks, &config(2, ""), sound);
    rig.wait_for_callbacks(1);
    rig.shared.request_test_panic();
    let deadline = Instant::now() + Duration::from_secs(5);
    while !rig.shared.faulted() {
        assert!(Instant::now() < deadline, "no fault");
        std::thread::sleep(Duration::from_millis(5));
    }
    // A faulted engine counts no more callbacks; the device goes on calling and gets silence.
    std::thread::sleep(Duration::from_millis(50));
    assert!(hooks.stop().is_some());
}

#[cfg(target_arch = "x86_64")]
#[test]
fn the_device_thread_runs_with_denormals_off() {
    let (rig, sound) = rig();
    let mut hooks = DeviceHooks::with_null_backend();
    start(&mut hooks, &config(2, ""), sound);
    rig.wait_for_callbacks(1);
    let seen = hooks.callback_float_control().expect("running");
    assert_eq!(seen & DENORMALS_OFF, DENORMALS_OFF, "{seen:#x}");
    assert!(hooks.stop().is_some());
}

#[test]
fn the_callback_does_not_allocate() {
    let (rig, sound) = rig();
    let mut callback = DirectCallback::new(sound);
    let mut out = vec![1.0f32; 960 * 4];
    // The first call publishes the thread id; the later ones are the ordinary path.
    for _ in 0..3 {
        no_alloc::run(|| callback.fill(&mut out, 4));
    }
    no_alloc::run(|| callback.gone());
    assert_eq!(rig.callbacks(), 3);
    assert_ne!(rig.thread_id(), 0);
    assert!(rig.shared.take_device_lost());
}
