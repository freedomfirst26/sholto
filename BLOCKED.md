# BLOCKED

- `dl.fbaipublicfiles.com` is refused by this cloud session's network allowlist (403, `host_not_allowed`), so the
  stem worker could not download Meta's htdemucs weights and `sholto-setup verify` could not be shown passing. Its
  failure path was checked instead (docs/plans/csharp-installer/e2e-linux.md, steps 9-10). Allow that host in the
  environment, or check `./sholto-setup verify` on the desktop (Task 13).
- Opening and merging the PR into develop is left to the desktop agent (this session's instructions: push the
  claude/* branch only).
