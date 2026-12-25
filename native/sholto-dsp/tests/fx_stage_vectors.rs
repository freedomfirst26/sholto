//! `fx-stage`: the output stage around a probe effect. Level A.

mod fx_r4_support;

use fx_r4_support::{EXACT, number, unit};
use sholto_dsp::Effect;
use sholto_dsp::fx::stage::{OutputStage, SCRATCH_FRAMES};

/// `y = 0.5 x + 0.5 previous x` per channel, as the exporter's probe.
struct Probe {
    previous: Vec<f32>,
    resets: usize,
    skip: bool,
}

impl Effect for Probe {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        for (i, sample) in buf.iter_mut().enumerate() {
            let x = *sample;
            *sample = 0.5 * x + 0.5 * self.previous[i % channels];
            self.previous[i % channels] = x;
        }
    }

    fn reset_state(&mut self) {
        self.previous.fill(0.0);
        self.resets += 1;
    }

    fn skip_at_mix_zero(&self) -> bool {
        self.skip
    }
}

#[test]
fn matches_the_vectors() {
    let Some(unit) = unit("fx-stage") else {
        return;
    };
    for case in unit.cases() {
        let mut probe = Probe {
            previous: vec![0.0; case.channels],
            resets: 0,
            skip: case.setup["skipDspAtMixZero"].as_bool().expect("skip"),
        };
        let dry = vec![0.0; SCRATCH_FRAMES * case.channels];
        let mut stage = OutputStage::new(48_000, case.channels, dry).expect("stage");
        for (n, step) in case.steps.iter().enumerate() {
            match step["op"].as_str().expect("op") {
                "set_mix" => stage.set_mix(number(&step["value"])),
                "reset" => stage.request_reset(),
                "process" => {
                    let mut buf = case.buffer(step);
                    stage.process(&mut buf, case.channels, &mut probe);
                    assert_eq!(step["resets"], probe.resets, "{}: step {n}", case.name);
                    case.check(n, step, &buf, EXACT);
                }
                other => panic!("{}: unknown op {other}", case.name),
            }
        }
    }
}
