#!/usr/bin/env python3
"""Is this branch ready to land? Run it before the final push (Python 3, standard library only).

    python3 tools/ship/check_branch.py                  # against origin/develop, fetched first
    python3 tools/ship/check_branch.py origin/main      # against another base

STOP lines are things that must not land: fix them and run it again (exit code 1). LOOK lines are things only a person or
an agent can judge from the change: read each one and act on it or not (exit code 0). It changes nothing and pushes nothing.
"""
import os
import re
import subprocess
import sys

ENGINE_LIB = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "dev", "engine_lib.py")
PRIVACY = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "privacy", "check_private_info.py")

# Working papers of one branch. They live on that branch only and never reach develop.
WORKING_PAPERS = re.compile(r"^(docs/(plans|superpowers|specs)/.*|\.job/.*|(.*/)?(BLOCKED|DEVIATIONS|PLAN|HANDOFF)\.md)$")
BRANCH_NAME = re.compile(r"^((feat|fix|refactor|docs|test|chore|ci|deps|perf|revert)/[a-z0-9.-]+|claude/.+|(release|hotfix)/v[\d.]+)$")
CLAUDE_TRAILER = re.compile(r"^co-authored-by:.*(claude|anthropic)", re.IGNORECASE | re.MULTILINE)
TEST_COUNTS = re.compile(r"\d+\s+(tests?\s+)?(passed|succeeded|green)|(passed|succeeded):?\s*\d+", re.IGNORECASE)

GESTURES = ("src/Sholto.Interface.Controller/Gestures/", "src/Sholto.Interface.Controller.Mappings/DdjFlx4/")
GUIDE = "src/Sholto.Interface.Faceplate.Devices/DdjFlx4/"


def git(*args):
    return subprocess.run(["git", "-c", "core.quotepath=off", *args], capture_output=True, text=True)


def lines(*args):
    done = git(*args)
    if done.returncode != 0:
        raise SystemExit(f"git {' '.join(args)}: {done.stderr.strip()}")
    return [line for line in done.stdout.split("\n") if line]


def added_lines(base, *paths):
    return [line[1:] for line in lines("diff", "-U0", f"{base}...HEAD", "--", *paths)
            if line.startswith("+") and not line.startswith("+++")]


def stops(base, branch):
    if branch in ("develop", "main", "HEAD"):
        yield (f"you are on {branch}. Work on a branch cut from develop (git switch -c <type>/<topic>); agents never commit to "
               "main or develop directly.")
        return
    if git("merge-base", "--is-ancestor", "HEAD", base).returncode == 0:
        yield (f"everything on this branch is already in {base}. If its pull request has merged, the branch is finished: commit "
               "nothing more to it and start a new one.")
        return
    if lines("status", "--porcelain", "--untracked-files=no"):
        yield "there are uncommitted changes. Commit them or put them back."
    behind = lines("rev-list", f"HEAD..{base}")
    if behind:
        yield f"{base} has {len(behind)} commit(s) this branch lacks. Merge it in (git merge {base}) and run the tests again."

    papers = [path for path in lines("ls-tree", "-r", "--name-only", "HEAD") if WORKING_PAPERS.match(path)]
    if papers:
        yield "plans, specs and notes stay off develop. Remove them in a last commit (git rm): " + ", ".join(papers[:5])

    log = git("log", "--no-merges", "--format=%h%x1f%ae%x1f%B%x1e", f"{base}..HEAD").stdout.split("\x1e")
    commits = [entry.strip("\n").split("\x1f") for entry in log if entry.strip()]
    trailers = [sha for sha, _, message in commits if CLAUDE_TRAILER.search(message)]
    if trailers:
        yield ("no Claude co-author trailer in commits: " + ", ".join(trailers[:5])
               + ". Reword them (git commit --amend for the last one) before the first push.")
    if any("noreply" not in email for _, email, _ in commits):
        yield ("a commit carries an email address that is not a noreply one, and this repository is public. Set "
               "git config user.email to the GitHub noreply address and redo the commit.")

    # CI does not build PRs into develop, so a stale committed library is caught here.
    if os.path.exists("native/prebuilt/engine.lock"):
        engine = subprocess.run([sys.executable, ENGINE_LIB, "check"], capture_output=True, text=True)
        if engine.returncode != 0:
            yield engine.stdout.strip()

    if os.path.exists(PRIVACY):
        privacy = subprocess.run([sys.executable, PRIVACY, "diff", base, "HEAD"], capture_output=True, text=True)
        if privacy.returncode != 0:
            yield "personal details, by place (never write a name: say 'the maintainer' or 'the DJ'):\n" + privacy.stdout.strip()


def looks(base, branch):
    if not BRANCH_NAME.match(branch):
        yield f"the branch name {branch} is not <type>/<short-topic> (feat, fix, refactor, docs, test, chore, ci, deps, perf)."
    changed = lines("diff", "--name-only", f"{base}...HEAD")

    def touched(*prefixes):
        return any(path.startswith(prefixes) for path in changed)

    if touched("src/", "get-sholto.sh", "install.sh") and "CHANGELOG.md" not in changed:
        yield ("src/ changed and CHANGELOG.md did not. Would a DJ notice if this were reverted? Then add one or two plain lines "
               "under ## Unreleased (New, Improved, Fixed or Housekeeping). If not, no line.")
    if "### New" in "\n".join(lines("diff", "-U20", f"{base}...HEAD", "--", "CHANGELOG.md")) and "CHANGELOG.md" in changed \
            and touched("src/") and "docs/features.md" not in changed:
        yield ("the changelog changed near ### New but docs/features.md did not. A new feature gets its bullet there and a few "
               "words in its row of the README's Features table.")
    if touched(*GESTURES) and not touched(GUIDE):
        yield (f"controller gestures changed but the on-screen guide did not. Check the control's sentence in {GUIDE}ddj-flx4.guide.json "
               "against what it does now.")
    if any(path.endswith(".axaml") or "/Controls/" in path for path in changed) and not touched("pictures/"):
        yield ("something on screen may have changed and no picture did. If it shows in a picture, or deserves one, retake it with "
               "tools/Sholto.Interface.MainUI.Harness/DocScreenshots/capture.sh (made-up songs only) and look at it.")
    if any("<PackageReference" in line for line in added_lines(base, "*.csproj")) and "THIRD-PARTY-NOTICES.md" not in changed:
        yield "a package reference was added or changed. A new package needs its licence in THIRD-PARTY-NOTICES.md."
    if touched("src/", "tests/") and not TEST_COUNTS.search("\n".join(lines("log", "--format=%B", f"{base}..HEAD"))):
        yield "no commit says how the tests went. Run the full suite once and put the pass and fail counts in the last commit."


def main(argv):
    base = argv[0] if argv else "origin/develop"
    if base.startswith("origin/") and git("fetch", "--quiet", "origin", base[len("origin/"):]).returncode != 0:
        print(f"LOOK  could not fetch {base}; comparing with the copy already here.")
    branch = lines("rev-parse", "--abbrev-ref", "HEAD")[0]

    stopped = list(stops(base, branch))
    for problem in stopped:
        print("STOP  " + problem)
    if branch not in ("develop", "main", "HEAD"):
        for question in looks(base, branch):
            print("LOOK  " + question)
    print("not ready" if stopped else "ready: nothing here stops the branch from landing")
    return 1 if stopped else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
