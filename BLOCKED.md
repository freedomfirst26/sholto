# BLOCKED

- **Stem self-test in the Linux e2e run (`sholto-setup verify`, step 4 of `docs/plans/csharp-installer/e2e-linux.md`).**
  The stem worker downloads Meta's htdemucs weights from `dl.fbaipublicfiles.com`, which this cloud session's network
  allowlist refuses (`connect_rejected, HTTP 403`). `verify` reported the failure clearly and exited 1; with
  `--no-stems` it exited 0. Needs a run on a machine that can reach that host (the desktop RC check in plan.md Task 13).
- **Merging into develop myself.** The task brief asked for a PR merged through `gh api`, but the same brief's
  unattended rules say "never open or merge PRs — the desktop does that" and "never push develop". I took the
  stricter reading: the `claude/*` branch is pushed with `origin/develop` merged in, and the PR/merge is left to the
  desktop agent.
