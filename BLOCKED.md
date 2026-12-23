# Status of this branch

Complete, not merged. An automated message said the job was restarted in a new session and asked for this work to be saved
without a pull request or a merge. Remove this file before merging the branch.

- Full suite after merging develop at 31f9a08: 5289 tests, 5288 passed, 0 failed, 1 skipped.
- Not done: separating a loud generated clip end to end. The model weights are on `dl.fbaipublicfiles.com`, which the
  network allowlist refuses (403). The write and read of loud stems is tested with generated stems instead.
