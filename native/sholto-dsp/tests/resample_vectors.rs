//! `sinc-kernel` and `sinc-read` against the vectors recorded from the C# engine. Level A: bit-identical.
mod resample_support;

use resample_support::{assert_same, int, number, size, unit};
use serde_json::Value;
use sholto_dsp::grain::StereoGrainSource;
use sholto_dsp::resample::{SincKernel, SincWork, VarispeedParams, sinc_read};

fn params(setup: &Value) -> VarispeedParams {
    let mut params = VarispeedParams {
        // Negative requests round up to the same minimums as 0.
        sinc_taps: u32::try_from(int(&setup["sincTaps"]).max(0)).expect("taps"),
        sinc_phases: u32::try_from(int(&setup["sincPhases"]).max(0)).expect("phases"),
        sinc_cutoff: number(&setup["sincCutoff"]),
        sinc_kaiser_beta: number(&setup["sincKaiserBeta"]),
        ..VarispeedParams::default()
    };
    if !setup["maxSpeed"].is_null() {
        params.max_speed = number(&setup["maxSpeed"]);
    }
    params
}

fn kernel(params: &VarispeedParams) -> SincKernel<Vec<f32>> {
    // Dirty memory: the tables must not depend on what was there.
    let memory = vec![9.0; SincKernel::<Vec<f32>>::table_len(params)];
    SincKernel::new(params, memory).expect("kernel")
}

#[test]
fn kernel_tables_match_the_vectors() {
    let Some(unit) = unit("sinc-kernel") else {
        return;
    };
    for case in &unit.cases {
        let name = case["name"].as_str().expect("name");
        let output = unit.floats(&case["output"]);
        let kernel = kernel(&params(&case["setup"]));
        for step in case["steps"].as_array().expect("steps") {
            assert_eq!(step["op"], "tables");
            assert_eq!(kernel.taps(), size(&step["taps"]), "{name}: taps");
            assert_eq!(kernel.phases(), size(&step["phases"]), "{name}: phases");
            assert_same(
                kernel.rows(),
                &output,
                &step["rows"],
                &format!("{name} rows"),
            );
            assert_same(
                kernel.row_deltas(),
                &output,
                &step["rowDeltas"],
                &format!("{name} rowDeltas"),
            );
            assert_same(
                kernel.fine(),
                &output,
                &step["fine"],
                &format!("{name} fine"),
            );
        }
    }
}

#[test]
fn reads_match_the_vectors() {
    let Some(unit) = unit("sinc-read") else {
        return;
    };
    for case in &unit.cases {
        let name = case["name"].as_str().expect("name");
        let setup = &case["setup"];
        let source = unit.floats(&setup["source"]);
        let mut source = StereoGrainSource::new(&source[..size(&setup["length"])]);
        let output = unit.floats(&case["output"]);
        let params = params(setup);
        let kernel = kernel(&params);
        let memory = vec![9.0; SincWork::<Vec<f32>>::window_len(&params)];
        let mut work = SincWork::new(&params, memory).expect("work");

        for (n, step) in case["steps"].as_array().expect("steps").iter().enumerate() {
            assert_eq!(step["op"], "read");
            let what = format!("{name} step {n}");
            let max_frames = size(&step["maxFrames"]);
            let mut out = vec![0.0; max_frames * 2];
            let mut src_frame = number(&step["srcFrame"]);
            let written = sinc_read(
                &kernel,
                &mut work,
                &mut source,
                &mut out,
                max_frames,
                number(&step["startSpeed"]) as f32,
                number(&step["endSpeed"]) as f32,
                size(&step["rampOffset"]),
                size(&step["rampFrames"]),
                &mut src_frame,
                number(&step["boundaryFrame"]),
                int(&step["maxSrcFrame"]),
            );
            assert_eq!(written, size(&step["written"]), "{what}: written");
            let after = number(&step["srcFrameAfter"]);
            assert!(
                src_frame.to_bits() == after.to_bits() || (src_frame.is_nan() && after.is_nan()),
                "{what}: position {src_frame}, expected {after}"
            );
            assert_same(&out, &output, &step["out"], &what);
        }
    }
}
