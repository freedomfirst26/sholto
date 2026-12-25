//! `sholto-rt-probe`: can this PC run a sound callback at a small buffer? Plays silence and times the callbacks.

mod args;
mod device;
mod histogram;
mod recorder;
mod rtkit;

use std::process::ExitCode;
use std::thread;
use std::time::{Duration, Instant};

use args::{Command, Options};
use device::{Device, PERIODS, SAMPLE_RATE};
use recorder::Recorder;

/// A callback is late when it comes more than this many periods after the one before.
const LATE_PERIODS: u64 = 3;
const PRIORITY: u32 = 20;
/// The most RealtimeKit allows a process to ask for.
const RTTIME_LIMIT_US: u64 = 200_000;
const FIRST_CALLBACK_TIMEOUT: Duration = Duration::from_secs(5);
/// Time after the priority request before gaps are counted, so that starting up is not measured.
const SETTLE: Duration = Duration::from_secs(1);

fn main() -> ExitCode {
    match args::parse(std::env::args().skip(1)) {
        Ok(Command::Help) => {
            println!("{}", args::USAGE);
            ExitCode::SUCCESS
        }
        Ok(Command::Run(options)) => match run(&options) {
            Ok(()) => ExitCode::SUCCESS,
            Err(error) => {
                eprintln!("sholto-rt-probe: {error}");
                ExitCode::FAILURE
            }
        },
        Err(error) => {
            eprintln!("sholto-rt-probe: {error}\n\n{}", args::USAGE);
            ExitCode::from(2)
        }
    }
}

fn run(options: &Options) -> Result<(), String> {
    let late_over_ms = u64::from(options.period_ms) * LATE_PERIODS;
    // Declared before the device, so it is dropped after the sound thread has stopped.
    let recorder = Recorder::new(late_over_ms * 1_000_000);
    let mut device = Device::new()?;

    let index = match &options.device {
        None => None,
        Some(wanted) => {
            let names = device.playback_names();
            let found = args::find_device(&names, wanted).ok_or_else(|| {
                format!(
                    "no playback device name contains '{wanted}'; there are:\n  {}",
                    names.join("\n  ")
                )
            })?;
            Some(found)
        }
    };

    if !device::set_rttime_limit(RTTIME_LIMIT_US) {
        println!("could not limit real-time CPU time; RealtimeKit is likely to refuse");
    }
    let opened = device.start(index, options.channels, options.period_ms, &recorder)?;
    println!(
        "device \"{}\" ({}): asked {} ms x {PERIODS}, {SAMPLE_RATE} Hz, {} ch; got {} frames x {}, {} Hz, {} ch",
        opened.name,
        opened.backend,
        options.period_ms,
        options.channels,
        opened.period_frames,
        opened.periods,
        opened.rate,
        opened.channels,
    );

    let thread_id = wait_for_callback(&recorder)?;
    match rtkit::make_realtime(std::process::id(), thread_id, PRIORITY) {
        Ok(()) => println!("real-time request (SCHED_RR {PRIORITY}): worked"),
        Err(error) => println!("real-time request (SCHED_RR {PRIORITY}): failed: {error}"),
    }
    let scheduling = device::scheduling_of(thread_id);
    println!("sound thread {thread_id} now runs as: {scheduling}");

    thread::sleep(SETTLE);
    println!("measuring for {} min, playing silence...", options.minutes);
    recorder.arm();
    let length = Duration::from_secs_f64(options.minutes * 60.0);
    let started = Instant::now();
    while let Some(left) = length.checked_sub(started.elapsed()) {
        thread::sleep(left.min(Duration::from_secs(1)));
    }
    let stalled = recorder.finish(recorder.now_ns());
    drop(device);

    if stalled {
        println!(
            "warning: callbacks had stopped before the end; the silence is counted as one gap"
        );
    }
    let gaps = &recorder.gaps;
    let ms = |ns: u64| ns as f64 / 1e6;
    println!(
        "summary: period {} ms, {} ch, {} min, {scheduling}: callbacks {}, late {} (gap over {late_over_ms} ms), \
         gap p50 {:.2} ms, p99 {:.2} ms, max {:.2} ms",
        options.period_ms,
        options.channels,
        options.minutes,
        gaps.count(),
        gaps.late(),
        ms(gaps.percentile_ns(50)),
        ms(gaps.percentile_ns(99)),
        ms(gaps.max_ns()),
    );
    Ok(())
}

/// The sound thread's id, which its first callback publishes.
fn wait_for_callback(recorder: &Recorder) -> Result<i32, String> {
    let started = Instant::now();
    while recorder.needs_thread_id() {
        if started.elapsed() > FIRST_CALLBACK_TIMEOUT {
            return Err("the device started but never asked for sound".to_string());
        }
        thread::sleep(Duration::from_millis(10));
    }
    Ok(recorder.thread_id())
}
