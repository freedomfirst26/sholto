//! Asks RealtimeKit for real-time priority through `busctl`, as the app does. Main thread only.

use std::io::Read;
use std::process::{Command, Stdio};
use std::thread;
use std::time::{Duration, Instant};

const SERVICE: &str = "org.freedesktop.RealtimeKit1";
const OBJECT: &str = "/org/freedesktop/RealtimeKit1";
const CALL_TIMEOUT: Duration = Duration::from_secs(5);

/// The `busctl` arguments that ask for SCHED_RR `priority` for one thread.
pub fn arguments(process_id: u32, thread_id: i32, priority: u32) -> Vec<String> {
    let mut args: Vec<String> = [
        "--system",
        "call",
        SERVICE,
        OBJECT,
        SERVICE,
        "MakeThreadRealtimeWithPID",
        "ttu",
    ]
    .map(String::from)
    .into();
    args.extend([
        process_id.to_string(),
        thread_id.to_string(),
        priority.to_string(),
    ]);
    args
}

pub fn make_realtime(process_id: u32, thread_id: i32, priority: u32) -> Result<(), String> {
    let mut child = Command::new("busctl")
        .args(arguments(process_id, thread_id, priority))
        .stdin(Stdio::null())
        .stdout(Stdio::null())
        .stderr(Stdio::piped())
        .spawn()
        .map_err(|e| format!("busctl did not start: {e}"))?;

    let started = Instant::now();
    let status = loop {
        match child.try_wait() {
            Ok(Some(status)) => break status,
            Ok(None) if started.elapsed() < CALL_TIMEOUT => {
                thread::sleep(Duration::from_millis(20));
            }
            outcome => {
                let _ = child.kill();
                let _ = child.wait();
                return Err(match outcome {
                    Err(e) => format!("waiting for busctl failed: {e}"),
                    _ => "busctl did not answer in time".to_string(),
                });
            }
        }
    };
    if status.success() {
        return Ok(());
    }
    let mut error = String::new();
    if let Some(mut stderr) = child.stderr.take() {
        let _ = stderr.read_to_string(&mut error);
    }
    Err(format!("busctl failed ({status}): {}", error.trim()))
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn call_matches_the_documented_command() {
        assert_eq!(
            arguments(10, 11, 20).join(" "),
            "--system call org.freedesktop.RealtimeKit1 /org/freedesktop/RealtimeKit1 \
             org.freedesktop.RealtimeKit1 MakeThreadRealtimeWithPID ttu 10 11 20"
        );
    }
}
