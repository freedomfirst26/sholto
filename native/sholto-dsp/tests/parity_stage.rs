//! `Effects/EffectOutputStageTests.cs` and `Effects/EffectSwitchOffTests.cs`.

mod parity_support;

use parity_support::{Fx, RATE, max_diff, noise};
use sholto_dsp::Effect;
use sholto_dsp::fx::stage::OutputStage;
use sholto_dsp::fx::{flanger, sweep};

const BLOCK: usize = 64;
const RAMP: usize = 240;

/// `FakeEffectDsp`: writes ones and counts.
#[derive(Default)]
struct Fake {
    processes: usize,
    resets: usize,
    skip: bool,
}

impl Effect for Fake {
    fn process(&mut self, buf: &mut [f32], _channels: usize) {
        self.processes += 1;
        buf.fill(1.0);
    }

    fn reset_state(&mut self) {
        self.resets += 1;
    }

    fn skip_at_mix_zero(&self) -> bool {
        self.skip
    }
}

fn stage() -> OutputStage<Vec<f32>> {
    let dry = vec![0.0; OutputStage::<Vec<f32>>::scratch_len(2)];
    OutputStage::new(RATE, 2, dry).unwrap()
}

fn run(stage: &mut OutputStage<Vec<f32>>, dsp: &mut Fake, blocks: usize) -> Vec<f32> {
    let mut out = vec![0.5_f32; blocks * BLOCK * 2];
    for block in out.chunks_mut(BLOCK * 2) {
        stage.process(block, 2, dsp);
    }
    out
}

#[test]
fn a_settled_mix_of_one_is_exactly_the_dsp_output() {
    let mut dsp = Fake::default();
    let out = run(&mut stage(), &mut dsp, 10);
    assert!(out.iter().all(|&v| v == 1.0));
    assert_eq!(dsp.processes, 10);
}

#[test]
fn a_settled_mix_of_zero_with_skip_bypasses_the_dsp_and_resets_once() {
    let mut stage = stage();
    let mut dsp = Fake {
        skip: true,
        ..Fake::default()
    };
    stage.set_mix(0.0);
    run(&mut stage, &mut dsp, 10);
    let before = dsp.processes;
    let out = run(&mut stage, &mut dsp, 5);
    assert!(out.iter().all(|&v| v == 0.5));
    assert_eq!((dsp.processes, dsp.resets), (before, 1));
}

#[test]
fn a_settled_mix_of_zero_without_skip_still_runs_the_dsp() {
    let mut stage = stage();
    let mut dsp = Fake::default();
    stage.set_mix(0.0);
    run(&mut stage, &mut dsp, 10);
    let before = dsp.processes;
    let out = run(&mut stage, &mut dsp, 5);
    assert!(out.iter().all(|&v| v == 0.5));
    assert_eq!((dsp.processes, dsp.resets), (before + 5, 0));
}

#[test]
fn a_reset_fades_to_zero_resets_once_and_returns() {
    let mut stage = stage();
    let mut dsp = Fake::default();
    stage.request_reset();
    let out = run(&mut stage, &mut dsp, 20);
    assert_eq!(dsp.resets, 1);
    let zero = (0..out.len() / 2).find(|&i| out[i * 2] == 0.0).unwrap();
    assert!((RAMP - 1..=RAMP + 1).contains(&zero), "zero at {zero}");
    for i in 1..=zero {
        assert!(out[i * 2] <= out[(i - 1) * 2], "rose at {i}");
    }
    for i in RAMP..RAMP + RAMP {
        assert!(out[(i + 1) * 2] >= out[i * 2], "fell at {i}");
    }
    assert!(out[(RAMP + RAMP + BLOCK) * 2..].iter().all(|&v| v == 1.0));
}

#[test]
fn a_not_a_number_mix_is_ignored_and_the_mix_clamps() {
    for (mix, expected) in [(f64::NAN, 1.0_f32), (5.0, 1.0), (-1.0, 0.5)] {
        let mut stage = stage();
        let mut dsp = Fake::default();
        stage.set_mix(mix);
        run(&mut stage, &mut dsp, 10);
        let out = run(&mut stage, &mut dsp, 2);
        assert!(out.iter().all(|&v| v == expected), "mix {mix}");
    }
}

#[test]
fn a_pad_effect_with_no_tail_returns_exactly_the_input_10_ms_after_off() {
    for (id, enabled) in [
        (sweep::ID, sweep::ENABLED_PARAM),
        (flanger::ID, flanger::ENABLED_PARAM),
    ] {
        let mut effect = Fx::new(id);
        effect.set(enabled, 1.0);
        let input = noise(0.2, 21);
        let wet = effect.run(&input, parity_support::BLOCK);
        assert!(
            max_diff(&wet, &input) > 0.01,
            "{id} should change the sound while on"
        );
        effect.set(enabled, 0.0);
        effect.run(&noise(0.01, 22), 64);
        let after = noise(0.3, 23);
        assert_eq!(effect.run(&after, parity_support::BLOCK), after, "{id}");
    }
}
