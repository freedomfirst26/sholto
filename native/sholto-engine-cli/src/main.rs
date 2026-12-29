//! `sholto-engine-cli`: plays a scenario script to a WAV file through `sh_render`, compares two renders, and lists the
//! sound devices. No sound card and no .NET are needed to play.

mod compare;
mod devices;
mod engine;
mod script;
mod sources;

use std::path::PathBuf;
use std::process::ExitCode;

const USAGE: &str = "usage:
  sholto-engine-cli play <script.json> --out <file.wav>
  sholto-engine-cli compare <a.wav> <b.wav> [--tolerance <x>]
  sholto-engine-cli devices";

enum Command {
    Play {
        script: PathBuf,
        out: PathBuf,
    },
    Compare {
        a: PathBuf,
        b: PathBuf,
        tolerance: f64,
    },
    Devices,
}

fn parse(args: &[String]) -> Result<Command, String> {
    let words: Vec<&str> = args.iter().map(String::as_str).collect();
    let tolerance = |text: &str| {
        text.parse::<f64>()
            .ok()
            .filter(|value| *value >= 0.0)
            .ok_or_else(|| format!("bad tolerance: {text}"))
    };
    match words.as_slice() {
        ["play", script, "--out", out] => Ok(Command::Play {
            script: script.into(),
            out: out.into(),
        }),
        ["compare", a, b] => Ok(Command::Compare {
            a: a.into(),
            b: b.into(),
            tolerance: 0.0,
        }),
        ["compare", a, b, "--tolerance", x] => Ok(Command::Compare {
            a: a.into(),
            b: b.into(),
            tolerance: tolerance(x)?,
        }),
        ["devices"] => Ok(Command::Devices),
        _ => Err(USAGE.into()),
    }
}

/// False when `compare` found a difference.
fn run(command: Command) -> Result<bool, String> {
    match command {
        Command::Play { script, out } => script::play_file(&script, &out).map(|()| true),
        Command::Compare { a, b, tolerance } => {
            let report = compare::files(&a, &b, tolerance)?;
            println!("{report}");
            Ok(report.matches())
        }
        Command::Devices => devices::list().map(|()| true),
    }
}

fn main() -> ExitCode {
    let args: Vec<String> = std::env::args().skip(1).collect();
    match parse(&args).and_then(run) {
        Ok(true) => ExitCode::SUCCESS,
        Ok(false) => ExitCode::FAILURE,
        Err(text) => {
            eprintln!("sholto-engine-cli: {text}");
            ExitCode::from(2)
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn words(line: &str) -> Vec<String> {
        line.split_whitespace().map(String::from).collect()
    }

    #[test]
    fn the_three_commands_parse() {
        assert!(matches!(
            parse(&words("play a.json --out a.wav")),
            Ok(Command::Play { .. })
        ));
        assert!(matches!(
            parse(&words("compare a.wav b.wav --tolerance 1e-4")),
            Ok(Command::Compare { tolerance, .. }) if tolerance == 1e-4
        ));
        assert!(matches!(parse(&words("devices")), Ok(Command::Devices)));
    }

    #[test]
    fn anything_else_is_refused() {
        for line in [
            "",
            "play a.json",
            "compare a.wav",
            "compare a b --tolerance -1",
        ] {
            assert!(parse(&words(line)).is_err(), "{line}");
        }
    }
}
