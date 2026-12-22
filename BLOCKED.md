# BLOCKED: branch `claude/sholto-develop-red-tests-0kjw7x` (develop red tests, for PR #163)

## What stopped me

- **Push refused.** `git push -u origin claude/sholto-develop-red-tests-0kjw7x` returns
  `The requested URL returned error: 403`. `gh api repos/freedomfirst26/sholto` reports
  `"push": false` for this session's GitHub token. So nothing reached GitHub: no branch, no PR into
  `develop`, no merge, no CI run, and PR #163 was not re-run.
- Fix: reconnect GitHub / give the Claude GitHub App write access to `freedomfirst26/sholto`
  (https://claude.ai/connect-github), then push this branch, or apply the patches
  (`/tmp/claude-0/s/390304593428/scratchpad/red-tests-patches/` or `/tmp/claude-0/s/390304593428/scratchpad/red-tests.bundle` in the session container).

## What is done (locally, all committed on this branch)

1. `test: drive the 33 rpm scratch test from one fixed clock` (plan step A). 28 Scratch/Platter tests pass;
   with a `Thread.Sleep(1)` per frame the 33 rpm test still passes (sleep removed again).
2. `test: clear only the test's own SQLite pool, not every pool` (step B.1–B.3). No `ClearAllPools` left in
   `tests/`. Storage.Tests passed 5 runs in a row (90/90), one under `taskset -c 0,1`.
3. `test: tag three wall-clock tests Timing and run Bench's Timing test` (step C). `scripts/ci-test.sh`
   still exists on develop, so Bench.Tests was added to its `timing()` list. `--list-tests` with
   `Category=Timing` shows KeyLock and DspHygiene (Audio) and the waveform layout test (MainUI).
4. Merged `origin/develop` @ 2e46db4 (dependabot package bumps).

## Step B.4 (package bump): already done on develop

Decompiled `SqliteConnectionInternal.Activate` from Microsoft.Data.Sqlite.Core on nuget.org:
10.0.11 and 10.0.12 set `_active = true` before `_outerConnection.SetTarget(...)` (the race);
10.0.13 to 10.0.16 set the owner first (the fix from dotnet/efcore #39012). The first fixed release is
**10.0.13**. Bumping only the Storage packages to 10.0.13 caused NU1605 downgrade errors for
`Microsoft.Extensions.Options` 10.0.11 in five projects, so I left it out. Dependabot PR #185 has since
moved develop to 10.0.16 for all three packages, which contains the fix, so nothing more is needed.

## Full suite (merged tree, `dotnet test Sholto.slnx -c Release`)

19 assemblies: 4859 passed, 0 failed, 11 skipped.
(An earlier run before the develop merge had one failure:
`SincVarispeedQualityTests.A_callback_costs_under_5_percent_of_its_budget(stems, 8)`, 683 ms. That test is
tagged Timing, and the unfiltered `dotnet test Sholto.slnx` runs it in parallel with everything else. Run
serially, the way CI's timing pass runs it, all 12 Audio Timing tests passed.)

## Side note, not changed

`SholtoStorage.ReadSetting` opens a *pooled* `Data Source={path};Mode=ReadOnly` connection, a different
pool key from the one `TempSqliteDatabase` now clears. That's harmless on Linux. If a test goes through it on
Windows, the file could stay locked at Dispose.

## Not done (needs push access)

- Push the branch, open the PR into `develop`, merge it with `--merge --delete-branch`.
- Re-run CI on PR #163 (`gh workflow run ci.yml --ref develop` or re-run its checks) and report it.
- This file must be removed before the branch merges into `develop`.
