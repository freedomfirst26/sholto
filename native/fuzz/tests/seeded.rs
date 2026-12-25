//! The fuzz targets without nightly: many seeded random byte streams through the same decoder.
//!
//! `SHOLTO_FUZZ_SEEDS`: seeds per profile (default 150). `SHOLTO_FUZZ_SECONDS`: keep going with further seeds until
//! this much time has passed. `SHOLTO_FUZZ_SEED`: run that one seed only, to reproduce a failure.

use std::panic::{AssertUnwindSafe, catch_unwind};
use std::sync::Arc;
use std::sync::atomic::{AtomicU64, Ordering};
use std::time::{Duration, Instant};

use sholto_fuzz::decode::{Profile, run};
use sholto_fuzz::host::Stats;

const DEFAULT_SEEDS: u64 = 150;
/// One seed taking this long is a hang.
const HANG: Duration = Duration::from_secs(120);
/// Failures after which a profile gives up.
const MAX_FAILURES: usize = 5;

/// SplitMix64.
struct Random(u64);

impl Random {
    fn next(&mut self) -> u64 {
        self.0 = self.0.wrapping_add(0x9E37_79B9_7F4A_7C15);
        let mut z = self.0;
        z = (z ^ (z >> 30)).wrapping_mul(0xBF58_476D_1CE4_E5B9);
        z = (z ^ (z >> 27)).wrapping_mul(0x94D0_49BB_1331_11EB);
        z ^ (z >> 31)
    }
}

fn stream(seed: u64) -> Vec<u8> {
    let mut random = Random(seed);
    let len = 16 + (random.next() % 4000) as usize;
    (0..len).map(|_| (random.next() >> 56) as u8).collect()
}

fn setting(name: &str) -> Option<u64> {
    std::env::var(name).ok().map(|text| {
        text.parse()
            .unwrap_or_else(|_| panic!("{name} is not a number"))
    })
}

/// Aborts the process if `beat` stops changing: a hung engine cannot be unwound.
fn watch(profile: Profile, beat: Arc<AtomicU64>) {
    std::thread::spawn(move || {
        let mut last = (u64::MAX, Instant::now());
        loop {
            std::thread::sleep(Duration::from_secs(1));
            let now = beat.load(Ordering::Relaxed);
            if now == u64::MAX {
                return;
            }
            if now != last.0 {
                last = (now, Instant::now());
            } else if last.1.elapsed() > HANG {
                eprintln!("{profile:?}: seed {now} has not finished in {HANG:?}");
                std::process::abort();
            }
        }
    });
}

/// Runs the seeds and reports every failing one, so that one bug does not hide the rest.
fn seeded(profile: Profile) {
    let only = setting("SHOLTO_FUZZ_SEED");
    let least = setting("SHOLTO_FUZZ_SEEDS").unwrap_or(DEFAULT_SEEDS);
    let budget = setting("SHOLTO_FUZZ_SECONDS").map(Duration::from_secs);
    let beat = Arc::new(AtomicU64::new(0));
    watch(profile, Arc::clone(&beat));

    let started = Instant::now();
    let mut total = Stats::default();
    let mut failures = Vec::new();
    let mut seed = only.unwrap_or(0);
    loop {
        beat.store(seed, Ordering::Relaxed);
        match catch_unwind(AssertUnwindSafe(|| run(profile, &stream(seed)))) {
            Ok(stats) => {
                total.renders += stats.renders;
                total.frames += stats.frames;
                total.lent += stats.lent;
                total.released += stats.released;
                total.queue_full += stats.queue_full;
            }
            Err(payload) => {
                let text = payload
                    .downcast_ref::<String>()
                    .map(String::as_str)
                    .or_else(|| payload.downcast_ref::<&str>().copied())
                    .unwrap_or("panic with no text");
                failures.push(format!("seed {seed}: {text}"));
            }
        }
        seed += 1;
        let time_left = budget.is_some_and(|budget| started.elapsed() < budget);
        if only.is_some() || failures.len() >= MAX_FAILURES || (seed >= least && !time_left) {
            break;
        }
    }
    beat.store(u64::MAX, Ordering::Relaxed);
    println!("{profile:?}: {seed} seeds, {total:?}");
    assert!(failures.is_empty(), "{profile:?}:\n{}", failures.join("\n"));

    // A decoder that stopped reaching the engine would pass everything.
    if only.is_none() {
        assert!(
            total.renders > 0 && total.frames > 0,
            "nothing was rendered"
        );
        assert!(total.lent > 0 && total.released > 0, "nothing was lent");
        if profile == Profile::Buffers {
            assert!(total.queue_full > 0, "the order ring never filled");
        }
    }
}

// The tests run side by side, so each takes the time budget in full.

#[test]
fn hostile_streams() {
    seeded(Profile::Hostile);
}

#[test]
fn tame_streams() {
    seeded(Profile::Tame);
}

#[test]
fn buffer_streams() {
    seeded(Profile::Buffers);
}
