//! Command-line options.

pub const DEFAULT_PERIOD_MS: u32 = 5;
pub const DEFAULT_MINUTES: f64 = 30.0;
pub const DEFAULT_CHANNELS: u32 = 2;
const MAX_PERIOD_MS: u32 = 1000;
const MAX_MINUTES: f64 = 24.0 * 60.0;

pub const USAGE: &str = "\
sholto-rt-probe: plays silence and measures how regularly the sound callback runs.

Usage: sholto-rt-probe [options]

  --period-ms N    buffer period in milliseconds, 1 to 1000 (default 5)
  --minutes M      how long to measure, up to 1440; fractions allowed (default 30)
  --device TEXT    first playback device whose name contains TEXT, ignoring case
                   (default: the system's default device)
  --channels 2|4   output channels (default 2)
  --help           show this help";

#[derive(Debug, Clone, PartialEq)]
pub struct Options {
    pub period_ms: u32,
    pub minutes: f64,
    pub device: Option<String>,
    pub channels: u32,
}

impl Default for Options {
    fn default() -> Self {
        Self {
            period_ms: DEFAULT_PERIOD_MS,
            minutes: DEFAULT_MINUTES,
            device: None,
            channels: DEFAULT_CHANNELS,
        }
    }
}

#[derive(Debug, Clone, PartialEq)]
pub enum Command {
    Help,
    Run(Options),
}

/// Parses the arguments that follow the program name. `--name value` and `--name=value` are both accepted.
pub fn parse<I: IntoIterator<Item = String>>(args: I) -> Result<Command, String> {
    let mut options = Options::default();
    let mut args = args.into_iter();
    while let Some(arg) = args.next() {
        let (name, inline) = match arg.split_once('=') {
            Some((name, value)) => (name.to_string(), Some(value.to_string())),
            None => (arg, None),
        };
        if name == "--help" || name == "-h" {
            return Ok(Command::Help);
        }
        if !matches!(
            name.as_str(),
            "--period-ms" | "--minutes" | "--device" | "--channels"
        ) {
            return Err(format!("unknown option '{name}'"));
        }
        let value = inline
            .or_else(|| args.next())
            .ok_or_else(|| format!("{name} needs a value"))?;
        match name.as_str() {
            "--period-ms" => {
                options.period_ms = value
                    .parse()
                    .ok()
                    .filter(|n| (1..=MAX_PERIOD_MS).contains(n))
                    .ok_or_else(|| {
                        format!("--period-ms must be a whole number from 1 to {MAX_PERIOD_MS}")
                    })?;
            }
            "--minutes" => {
                options.minutes = value
                    .parse()
                    .ok()
                    .filter(|m: &f64| *m > 0.0 && *m <= MAX_MINUTES)
                    .ok_or_else(|| {
                        format!("--minutes must be above 0 and at most {MAX_MINUTES}")
                    })?;
            }
            "--channels" => {
                options.channels = match value.as_str() {
                    "2" => 2,
                    "4" => 4,
                    _ => return Err("--channels must be 2 or 4".to_string()),
                };
            }
            _ => {
                if value.is_empty() {
                    return Err("--device needs some text".to_string());
                }
                options.device = Some(value);
            }
        }
    }
    Ok(Command::Run(options))
}

/// Index of the first name that contains `text`, ignoring case.
pub fn find_device(names: &[String], text: &str) -> Option<usize> {
    let wanted = text.to_lowercase();
    names
        .iter()
        .position(|name| name.to_lowercase().contains(&wanted))
}

#[cfg(test)]
mod tests {
    use super::*;

    fn run(args: &[&str]) -> Result<Command, String> {
        parse(args.iter().map(|a| a.to_string()))
    }

    #[test]
    fn no_arguments_gives_the_defaults() {
        let expected = Options {
            period_ms: 5,
            minutes: 30.0,
            device: None,
            channels: 2,
        };
        assert_eq!(run(&[]), Ok(Command::Run(expected)));
    }

    #[test]
    fn every_option_is_read_in_both_forms() {
        let expected = Options {
            period_ms: 20,
            minutes: 0.1,
            device: Some("DDJ".to_string()),
            channels: 4,
        };
        let spaced = [
            "--period-ms",
            "20",
            "--minutes",
            "0.1",
            "--device",
            "DDJ",
            "--channels",
            "4",
        ];
        let joined = [
            "--period-ms=20",
            "--minutes=0.1",
            "--device=DDJ",
            "--channels=4",
        ];
        assert_eq!(run(&spaced), Ok(Command::Run(expected.clone())));
        assert_eq!(run(&joined), Ok(Command::Run(expected)));
    }

    #[test]
    fn help_wins() {
        assert_eq!(run(&["--help"]), Ok(Command::Help));
        assert_eq!(run(&["-h"]), Ok(Command::Help));
    }

    #[test]
    fn bad_input_is_refused() {
        for args in [
            &["--period-ms", "0"][..],
            &["--period-ms", "2.5"],
            &["--period-ms", "1001"],
            &["--minutes", "0"],
            &["--minutes", "-1"],
            &["--minutes", "nan"],
            &["--minutes", "inf"],
            &["--channels", "3"],
            &["--device", ""],
            &["--device"],
            &["--loud"],
            &["extra"],
        ] {
            assert!(run(args).is_err(), "{args:?}");
        }
    }

    #[test]
    fn device_search_takes_the_first_match_ignoring_case() {
        let names = vec![
            "Built-in Audio".to_string(),
            "DDJ-FLX4 Analog Surround 4.0".to_string(),
            "DDJ-FLX4 (second)".to_string(),
        ];
        assert_eq!(find_device(&names, "ddj-flx4"), Some(1));
        assert_eq!(find_device(&names, "speaker"), None);
    }
}
