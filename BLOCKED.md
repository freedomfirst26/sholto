# BLOCKED

GitHub write access is refused in this cloud session, so the branch could not be pushed and nothing after
the commit ran: no PR, no `gh workflow run ci.yml`, no merge.

- `git push -u origin claude/xunit-v3-mtp-migration-h164fx` -> `The requested URL returned error: 403`
  (also for a no-op push of origin/develop, and for the lowercase repo URL).
- `gh api repos/freedomfirst26/sholto` -> `"permissions": {"push": false, "pull": true}`.
- Not reachable through the proxy: `productionresultssa10.blob.core.windows.net` (CI artifact download, used
  only to compare old TRX counts; compared locally instead), `dc.services.visualstudio.com` (MTP telemetry;
  CI now opts out), `av-build-tel-api-v1.avaloniaui.net` (Avalonia build telemetry, harmless).

Fix: reconnect GitHub at https://claude.ai/connect-github and make sure the Claude GitHub App is installed
on freedomfirst26/sholto with write access, then push this branch (or apply the patch shipped with the
session: `git am 0001-*.patch` on develop), open the PR into develop, run
`gh workflow run ci.yml --ref <branch>`, and merge if CI shows no new failures.

## Local results (full suite, run once at the end)

- Build: `dotnet build Sholto.slnx -c Release` 0 errors.
- Parallel pass (`--filter-not-trait "Category=Timing"`, 4 modules at a time): 19 modules, 4860 tests,
  4849 passed, 11 skipped, 0 failed, 76 s. MainUI 1422, App 1162, Audio 653 (+2 skipped; same 655 as
  VSTest on origin/develop locally; the plan's 658 came from a different environment).
- Timing pass (`--filter-trait "Category=Timing" --parallel none`, 1 module at a time, `--ignore-exit-code 8`):
  10 tests (5 methods; the Audio one is a 6-row theory) in 4 modules, including Bench LoadStall, all passed,
  34 s. 19 TRX in TestResults/timing.
- Known flaky tests under the new runner: ScratchEngineNaturalMapping 33 rpm, Storage SQLite ObjectDisposed
  and the timing budgets all passed in this one run.
