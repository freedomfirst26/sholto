---
description: Sholto release — get develop ready, promote it to main, tag, publish the website
---

Work out the version yourself; do not ask the user. **Agents never push to `main`, never merge a PR into `main`
and never tag a final release**: they do sections 1 to 4, then print the commands of sections 5 and 6 for the
maintainer and stop.

A release promotes `develop` to `main` directly, through one PR with head `develop` and base `main` (v1.5.0: PR #163).
There is no `release/` branch, unless the maintainer asks for one (see "With a release branch" at the end).

- **Never delete `develop`.** It is the head of that PR, so never pass `--delete-branch` when merging it and never press
  "Delete branch" afterwards.
- **Everything merged into `develop` while the PR is open goes into the release.** Once the changelog is cut, merge
  nothing into `develop` but fixes for this release, until the final tag is pushed.

`gh pr` and `gh run` are refused in cloud sessions: use `gh api` there.

# 1. Gather facts (on `develop`, clean and up to date)

```bash
git fetch origin --tags                       # a shallow clone (cloud) also needs: git fetch --unshallow --tags origin develop main
git switch develop && git pull --ff-only
LAST=$(git describe --tags --abbrev=0 --exclude '*-rc*' --exclude 'models-*'); echo "$LAST"   # last final tag
git log --oneline $LAST..HEAD
git log --oneline HEAD..origin/main           # must be empty; if not, merge main into develop first
git status --porcelain
sed -n '/^## Unreleased/,/^## v/p' CHANGELOG.md
gh api repos/freedomfirst26/sholto/actions/workflows --jq '.workflows[]|[.name,.state]|@tsv'
gh api 'repos/freedomfirst26/sholto/pulls?base=main&head=freedomfirst26:develop&state=open' --jq '.[]|[.number,.title]|@tsv'
```

# 2. Checks. Report every failure before doing anything else.

- **Uncommitted changes?** Stop; a release is cut from a clean tree.
- **Is `## Unreleased` empty?** Nothing to release. Stop.
- **Controller behaviour changed without the guide following?**
  ```bash
  git diff --name-only $LAST..HEAD -- src/Sholto.Interface.Controller/Gestures/ src/Sholto.Interface.Controller.Mappings/ src/Sholto.App/
  git diff --name-only $LAST..HEAD -- src/Sholto.Interface.Faceplate.Devices/
  ```
  First list non-empty and second empty means a gesture probably changed and the in-app
  guide did not follow. Gestures are recognised in `GestureRecognizer` and turned into
  commands in `GestureCommandTranslator` (both in `src/Sholto.Interface.Controller/Gestures/`);
  device mappings live in `src/Sholto.Interface.Controller.Mappings/`. Check the gesture's arm in
  the translator, and the handlers in `src/Sholto.App` it dispatches to, against its sentence in
  `ddj-flx4.guide.json` (under `src/Sholto.Interface.Faceplate.Devices/DdjFlx4/`). The translator
  plus those handlers are the only authority on what a gesture does.
- **Does the changelog still tell the truth?** Read every line under `## Unreleased` and
  spot-check the doubtful ones against the code.
- **Is the website ready?** It goes live from `main` in section 6, so its text must already be right on `develop`.
  Read `site/index.html` against the new changelog section, then run `python3 site/check.py`: it must end in `PASS`.
- **Does it build and test?** Stop any Sholto instance you started yourself first (never one you did not start).
  ```bash
  dotnet build Sholto.slnx -c Release -nologo
  dotnet test --solution Sholto.slnx -c Release --no-build
  ```
  No test is known to fail every time: the three gesture and guide tests this file used to excuse now pass, so a
  failure there blocks the release. Two are known to fail now and then on a busy machine; run the class again alone
  (`dotnet test --project tests/Sholto.App.Audio.Tests -c Release --no-build --filter-class "*<class>"`), and it only
  counts as flaky if it passes there:
  - `SincVarispeedQualityTests.A_callback_costs_under_5_percent_of_its_budget` (CPU time, mostly stems at speed 8);
  - `RouterAllocationTests.The_router_callback_allocates_nothing` (failed CI on 2026-12-23).

  Any other failure blocks the release. A flaky failure in CI still turns the required check red: re-run the failed
  job (section 4), never skip the test.

# 3. Version, CI switch, changelog

**Version.** Semver from the last final tag: breaking change or major rewrite -> major; anything under `### New` -> minor;
only Fixed/Improved/Housekeeping -> patch. State the version and the one-line reason.
Licence statements are GPL-3.0-or-later from v1.4.0; leave them alone for later releases.

**Turn CI on before cutting the changelog.** The CI workflow can be switched off (`disabled_manually` in the list from
section 1). `main` requires its `build-and-test` check, so with CI off the PR can never be merged. Commits pushed while
it was off get no run afterwards, which is why this comes before the changelog commit. `release.yml` also calls
`ci.yml` to test the tag, so leave CI on until the release is published.

```bash
gh workflow enable CI
```

**Cut the changelog on `develop`.** On a work branch from `develop`, rename `## Unreleased` to `## vX.Y.Z — YYYY-MM-DD`
and add a fresh empty `## Unreleased` above it. Change nothing else. `release.yml` finds the notes by the `vX.Y.Z`
right after `## `. Merge it into `develop` by PR as usual; the agent does this itself.

```bash
git switch -c docs/changelog-vX.Y.Z develop
git add CHANGELOG.md && git commit -m "changelog: cut vX.Y.Z"
git push -u origin docs/changelog-vX.Y.Z
gh pr create --base develop --title "changelog: cut vX.Y.Z" --body "Cuts the vX.Y.Z notes."
gh pr merge docs/changelog-vX.Y.Z --merge --delete-branch     # this work branch only, never develop
```

**Release candidate** (skip only if the maintainer says so). Tag the merged changelog commit on `develop`; an RC tag does
not have to be on `main`. `release.yml` builds it as a prerelease from the same `## vX.Y.Z` notes.

```bash
git switch develop && git pull --ff-only
git tag -a vX.Y.Z-rc.1 -m "vX.Y.Z-rc.1" && git push origin vX.Y.Z-rc.1
```

The maintainer tests it on their decks. Each fix lands on `develop` by PR, with its changelog line under `## vX.Y.Z`,
and gets the next tag (`-rc.2`, ...).

# 4. The PR into `main`, and its two checks

Use the open `develop` -> `main` PR if there is one (section 1 lists it); otherwise open it:

```bash
gh pr create --base main --head develop --title "release: vX.Y.Z" --body "Promotes develop to main for vX.Y.Z."
gh pr checks <N>
```

Both must be green on the PR's **latest** commit:

- **`build-and-test`** (CI): GitHub enforces this one. If it is missing, CI was off when the commit was pushed: enable CI
  and start it with `gh workflow run ci.yml --ref develop`, then look that the check shows on the PR. If a known flaky
  test failed, `gh run rerun <run id> --failed`.
- **`privacy`** (`.github/workflows/privacy.yml`): runs on every pull request, this one included, over every line,
  file name and commit message since `main`, plus the PR title and body. GitHub does **not** block the merge on it, so
  look yourself. Red: read the log (it names the place, never the text), fix it on `develop` or edit the PR text. Green
  with the warning "SHOLTO_PRIVATE_TERMS is not set" means only the general patterns were checked, not the private
  terms: tell the maintainer.

Now print sections 5 and 6 with the real version and numbers filled in, and stop.

# 5. Promote (the maintainer runs these)

```bash
git fetch origin --tags
git diff --stat vX.Y.Z-rc.N origin/develop    # must be empty: develop is still the tested RC
gh pr checks <N>                              # build-and-test and privacy both green
gh pr merge <N> --merge --match-head-commit $(git rev-parse origin/develop)   # MERGE COMMIT, never --squash or --rebase; NEVER --delete-branch
git switch main && git pull --ff-only
git diff --stat vX.Y.Z-rc.N HEAD              # must be empty: main is the tested RC
git tag -a vX.Y.Z -m "vX.Y.Z"                 # on the merge commit
git push origin vX.Y.Z                        # release.yml rejects a final tag that is not on origin/main
gh run list --workflow release.yml --limit 1  # wait for it to finish green
gh release view vX.Y.Z                        # three assets: the archive, its version-less alias, sholto-setup-linux-x64
```

Without an RC, skip the two `git diff` lines.

# 6. After the release is published

**Website: start it by hand, from `main`.** `pages.yml` is meant to run when a release is published, but it did not for
v1.4.0, v1.4.1 or v1.4.2: `release.yml` publishes with GitHub's own workflow token, and GitHub starts no other
workflow from that. A run from any other branch is skipped.

```bash
gh run list --workflow pages.yml --limit 3    # did it start by itself this time?
gh workflow run pages.yml --ref main          # if not
gh run watch                                  # then open https://freedomfirst26.github.io/sholto/ and check it
```

**Merge `main` back into `develop`**, so `develop` holds the merge commit and the next `git describe` finds the tag. An
agent may do this one. Again no `--delete-branch`: the head is `main`.

```bash
gh pr create --base develop --head main --title "chore: merge main back after vX.Y.Z" --body "Brings the vX.Y.Z merge commit back."
gh pr merge <M> --merge
```

If the maintainer keeps CI off between releases: `gh workflow disable CI`, only once `release.yml` has finished.

# With a release branch

Only when the maintainer asks, so that `develop` can move on while an RC is tested. The same steps, except:

- After the changelog is cut on `develop`: `git switch -c release/vX.Y.Z develop && git push -u origin release/vX.Y.Z`. CI runs on every push to it.
- RC tags and fixes go on `release/vX.Y.Z`. After each fix, merge the branch into `develop` by PR, without deleting it.
- The PR into `main` has head `release/vX.Y.Z`, and section 5 compares with `origin/release/vX.Y.Z`, not `origin/develop`.
- Delete `release/vX.Y.Z` after the merge back. Still never `develop`.

# Hotfix

`git switch -c hotfix/vX.Y.Z main`, fix, cut its changelog section there, then a PR into `main` with the same two checks
(CI on first). The maintainer merges it with a merge commit, tags `vX.Y.Z` and starts the website if `site/` changed.
Then merge `main` into `develop` and delete the hotfix branch.

# Report format

Short. Passed checks get one line total. Spend the words on failures, the version and why, and the commands to run.
