# BLOCKED / not done (Task 17, first-run tutorial)

Everything in Task 17 is done: docs, changelog, picture, the full suite (19 projects, 3536 passed, 0 failed,
11 skipped), and feat/first-run-tutorial merged into develop (PR #61, merge commit 0710233).

The by-hand CI run did not go green: https://github.com/freedomfirst26/sholto/actions/runs/50533090887
- Linux `build-and-test`: success.
- `windows`: 5 test failures, none in tour code (they come from develop's installer/scheduling work):
  - Sholto.App.Setup.Tests: DesktopEntryFactoryTests.It_writes_the_lines_get_sholto_wrote and
    .The_icon_sits_in_the_app_folder (expects `/home/a/sholto/sholto.png`, gets `/home/a/sholto\sholto.png`);
    WindowsRuntimeDependenciesTests.Present_ffmpeg_is_put_on_the_user_path_and_not_reinstalled (expects `/ff/bin`,
    gets `\ff\bin`) and .It_installs_with_the_pinned_winget_id. The tests build paths with `/` but the code uses
    Path.Combine, which gives `\` on Windows.
  - Sholto.App.Analysis.Tests: WindowsThreadSchedulingTests.A_thread_goes_idle_and_stays_idle_when_asked_again
    (WindowsThreadSchedulingTests.cs:44, Assert.True failed), probably timing on the CI runner.
  Not fixed here: those files are outside Task 17's ownership map. They need a fix before the next release branch,
  because CI runs on release/** and the PR into main.
