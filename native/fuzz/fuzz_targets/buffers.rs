#![no_main]

use libfuzzer_sys::fuzz_target;
use sholto_fuzz::decode::{Profile, run};

fuzz_target!(|data: &[u8]| {
    run(Profile::Buffers, data);
});
