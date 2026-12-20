---
name: spatten-feature
description: Use when finishing a builder job or work branch, before the final push or merge, when a brief says "spatten-feature" or "WHEN DONE", when deciding whether a change needs a CHANGELOG line or a README Features entry, or when about to delete a branch after its PR merged (including when the delete is refused).
---
<!-- canonical: ~/.claude/skills/spatten-feature/SKILL.md; edit there, then sync -->

# spatten-feature

Ship a change so its user can find it: a CHANGELOG line, a README Features mention for a new feature, one merge,
one branch-delete attempt, then nothing more on that branch.

**Core rule: everything goes on the branch before the merge. After the merge the branch is finished: you may try to
delete it, and you never commit to it again.**

## 1. Read the project's hook

Open the repo's CLAUDE.md and find "Shipping a feature (spatten-feature)". It names the changelog file and headings,
where features are listed, the base branch and how to merge. Follow it where it differs from this skill. If the
section is missing: changelog = CHANGELOG.md, features = README.md "## Features", base = the repo's default branch,
merge as the brief says. A file or section that does not exist is skipped and reported, never created.

## 2. Classify the change

| Change | CHANGELOG | README Features |
|---|---|---|
| New thing a user can do, see or hear | New | add it (extend its area's row, or a new row for a new area) |
| Existing thing works visibly differently | Improved | edit a row only if its words are now wrong |
| Bug a user could hit, now fixed | Fixed | no |
| Install, size or speed a user notices | Housekeeping (or Improved) | no |
| Refactor, tests, CI, dev docs, CLAUDE.md, briefs | nothing | no |
| Feature behind an off-by-default dev flag | nothing until it ships | no |

Test: would the person using the app notice if this commit were reverted? No: no line, no README change.

## 3. CHANGELOG line

Under `## Unreleased`, in the heading from step 2 (create the heading inside Unreleased if missing). One or two
lines for the user, not a developer: what they can now do and where (menu, key, button). No class, file or branch names.

    - **Choose where your mix recordings go.** Settings > Recording folder shows where recordings are saved, with
      Change to pick another.

## 4. README Features (new features only)

Find the feature's area in the Features list. Extend that area's row by a few words, or add one row if no area fits.
Same voice and length as the rows around it. If the project keeps a full list elsewhere (Sholto: docs/features.md),
add the full bullet there too.

    | **Record your mix** | One click records your mix to a WAV or FLAC file. |

## 5. Merge

Commit steps 3-4 with the work. Run the full test suite once (project rule), merge the latest base branch in, push your
branch, then merge as the hook or brief says. Cloud: `gh api repos/<owner>/<repo>/pulls` to open,
`gh api -X PUT repos/<owner>/<repo>/pulls/<n>/merge -f merge_method=merge` to merge; `gh pr` is refused in cloud.

## 6. Delete the branch: once

- Local: `gh pr merge --merge --delete-branch` (or `git push origin --delete <branch>`), then `git branch -D` and
  `git worktree remove`.
- Cloud: `gh api -X DELETE repos/<owner>/<repo>/git/refs/heads/<branch>`. The cloud proxy refuses this by design.
  **Refused = done.** The desktop sweep (`~/.claude/skills/spatten-feature/scripts/branch_sweep.py`) deletes merged branches.

Never delete a branch with an open PR, or one you have not just merged.

## 7. After the merge: hands off

Do not commit, amend or push to the merged branch for any reason: not BLOCKED.md, not a note about the refused
delete, not a report, not a typo fix. A commit after the merge makes the branch look unmerged and it piles up.
A late fix is a new branch from the updated base, or one line in your final message.

| Thought | Reality |
|---|---|
| "The delete was refused, I'll note it in BLOCKED.md so someone deletes it by hand" | Refusal is expected. The sweep deletes it. The note is the bug. Stop. |
| "The header says note denied tools in BLOCKED.md" | That applies before the merge only. After it, nothing is blocked. |
| "I'll push one small follow-up to the same branch" | New branch from base, or put it in your final message. |
| "This is a fix, it deserves a README line" | Fixes go in CHANGELOG Fixed only. |
| "The refactor touched UI code, so it is user-visible" | Only if a user would notice a revert. |
| "No CHANGELOG.md here, I'll create one" | Skip and report. Creating one is a separate decision. |
| "CLAUDE.md has no changelog rules, so I'll skip the README" | New feature: the README Features list still gets it. |

## 8. Report

End your final message with one line:

    spatten-feature: CHANGELOG <New|Improved|Fixed|Housekeeping|none> | README <row name|none: reason> | merged <PR # or sha> | branch <deleted|delete refused, left for sweep>
