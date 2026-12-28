//! `grain-stereo` and `grain-stem` against the vectors recorded from the C# engine. Level A: bit-identical.
mod resample_support;

use resample_support::{assert_same, int, number, size, unit};
use sholto_dsp::GrainSource;
use sholto_dsp::grain::{StemGrainSource, StemMix, StereoGrainSource};

#[test]
fn stereo_reads_match_the_vectors() {
    let Some(unit) = unit("grain-stereo") else {
        return;
    };
    for case in &unit.cases {
        let name = case["name"].as_str().expect("name");
        let setup = &case["setup"];
        let samples = unit.floats(&setup["source"]);
        let mut source = StereoGrainSource::new(&samples[..size(&setup["length"])]);
        assert_eq!(source.frame_count(), size(&setup["frameCount"]), "{name}");
        let output = unit.floats(&case["output"]);
        for (n, step) in case["steps"].as_array().expect("steps").iter().enumerate() {
            assert_eq!(step["op"], "read");
            let mut out = vec![9.0; size(&step["frames"]) * 2];
            source.read_frames(int(&step["startFrame"]), &mut out);
            assert_same(&out, &output, &step["out"], &format!("{name} step {n}"));
        }
    }
}

#[test]
fn stem_reads_match_the_vectors() {
    let Some(unit) = unit("grain-stem") else {
        return;
    };
    for case in &unit.cases {
        let name = case["name"].as_str().expect("name");
        let setup = &case["setup"];
        let stems: Vec<Vec<f32>> = setup["stems"]
            .as_array()
            .expect("stems")
            .iter()
            .map(|file| unit.floats(file))
            .collect();
        let length = size(&setup["length"]);
        let mut source = StemGrainSource::new([
            &stems[0][..length],
            &stems[1][..length],
            &stems[2][..length],
            &stems[3][..length],
        ]);
        assert_eq!(source.frame_count(), size(&setup["frameCount"]), "{name}");
        let output = unit.floats(&case["output"]);
        for (n, step) in case["steps"].as_array().expect("steps").iter().enumerate() {
            match step["op"].as_str().expect("op") {
                "set_mix" => {
                    let gains = &step["gains"];
                    source.set_mix(StemMix {
                        gains: [0, 1, 2, 3].map(|i| number(&gains[i]) as f32),
                        looping: step["looping"].as_bool().expect("looping"),
                        loop_start_frame: int(&step["loopStartFrame"]),
                        loop_end_frame: int(&step["loopEndFrame"]),
                        fade_frames: int(&step["fadeFrames"]),
                    });
                }
                "read" => {
                    let mut out = vec![9.0; size(&step["frames"]) * 2];
                    source.read_frames(int(&step["startFrame"]), &mut out);
                    assert_same(&out, &output, &step["out"], &format!("{name} step {n}"));
                }
                op => panic!("unknown op {op}"),
            }
        }
    }
}
