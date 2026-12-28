//! What must stay true of the interface itself.

use std::mem::size_of;

use sholto_engine::abi::*;

const SOURCE: &str = include_str!("../src/abi.rs");

/// The text of every exported signature, from `extern "C" fn` to its body.
fn exported_signatures() -> Vec<&'static str> {
    SOURCE
        .split("#[unsafe(no_mangle)]")
        .skip(1)
        .map(|item| item.split('{').next().expect("a signature"))
        .collect()
}

#[test]
fn no_exported_function_takes_a_function_pointer() {
    let signatures = exported_signatures();
    assert!(signatures.len() > 30, "found {}", signatures.len());
    for signature in signatures {
        let parameters = signature.split_once('(').expect("a parameter list").1;
        assert!(
            !parameters.contains("fn(") && !parameters.contains("Fn"),
            "{signature}"
        );
    }
    let generated = include_str!(concat!(env!("OUT_DIR"), "/NativeMethods.g.cs"));
    assert!(!generated.contains("delegate"));
}

#[test]
fn the_generated_file_is_up_to_date() {
    let fresh = include_str!(concat!(env!("OUT_DIR"), "/NativeMethods.g.cs"));
    let committed = include_str!("../../../src/Sholto.App.Audio.Native/NativeMethods.g.cs");
    assert_eq!(
        fresh, committed,
        "run cargo build in native/ and commit NativeMethods.g.cs"
    );
}

#[test]
fn every_exported_function_and_error_reaches_the_generated_file() {
    let generated = include_str!(concat!(env!("OUT_DIR"), "/NativeMethods.g.cs"));
    for signature in exported_signatures() {
        let name = signature
            .split("fn ")
            .nth(1)
            .and_then(|s| s.split('(').next());
        let name = name.expect("a name");
        assert!(
            generated.contains(&format!("EntryPoint = \"{name}\"")),
            "{name}"
        );
    }
    assert!(generated.contains("internal const int SH_ERR_PANIC = -7;"));
    assert!(generated.contains("internal const int SH_OK = 0;"));
}

#[test]
fn struct_sizes_are_the_documented_ones() {
    let mut sizes = [0u32; SH_STRUCT_COUNT as usize];
    // SAFETY: room for `SH_STRUCT_COUNT`.
    let code = unsafe { sh_abi_sizes(sizes.as_mut_ptr(), SH_STRUCT_COUNT) };
    assert_eq!(code, SH_OK);
    assert_eq!(sizes, [200, 240, 264, 272, 24, 40, 56, 96, 24]);
    assert_eq!(size_of::<sh_options>(), 200);
    // SAFETY: a wrong count writes nothing.
    let code = unsafe { sh_abi_sizes(sizes.as_mut_ptr(), 8) };
    assert_eq!(code, SH_ERR_VERSION);
    assert_eq!(sh_abi_version(), SH_ABI_VERSION);
}

#[test]
fn the_effect_table_is_the_chain_in_order() {
    let mut count = 0;
    // SAFETY: a null output with no capacity asks for the total.
    unsafe {
        assert_eq!(sh_effect_params(std::ptr::null_mut(), 0, &mut count), SH_OK);
    }
    let blank = sh_effect_param_info {
        effect: 0,
        param: 0,
        min: 0.0,
        max: 0.0,
        def: 0.0,
        curve: 0,
    };
    let mut rows = vec![blank; count as usize];
    // SAFETY: room for `count`.
    unsafe {
        assert_eq!(
            sh_effect_params(rows.as_mut_ptr(), count, &mut count),
            SH_OK
        );
    }
    let mut effects: Vec<u32> = rows.iter().map(|r| r.effect).collect();
    effects.dedup();
    assert_eq!(effects, (0..SH_EFFECT_COUNT).collect::<Vec<_>>());
    assert!(rows.iter().filter(|r| r.param == 100).count() == SH_EFFECT_COUNT as usize);
    assert!(rows.iter().all(|r| r.curve <= 2));
}

#[test]
fn the_default_config_carries_the_csharp_defaults() {
    let config = sh_engine_config::default();
    assert_eq!(
        (
            config.sample_rate,
            config.deck_count,
            config.limiter_ceiling_db
        ),
        (48_000, 2, -1.0)
    );
    let o = config.options;
    assert_eq!(
        (
            o.varispeed_sinc_taps,
            o.key_lock_window_frames,
            o.timing_gap_bucket_count
        ),
        (32, 1536, 400)
    );
}
