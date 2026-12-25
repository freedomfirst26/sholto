### 9.6 Standing rules (paste under every brief)

```
Standing rules for this job (Sholto, repository freedomfirst26/sholto):
- Never write any person's name anywhere: code, comments, tests, docs, commit messages, branch names. Say "the maintainer" or "the DJ".
- No co-author trailer on commits.
- Touch only the files your brief says you own. If you need a change elsewhere, stop and report it; do not make it.
- Do not change a frozen interface (docs/plans/rust-engine/frozen/). Report what you need instead.
- C#: no statics except where the language or a framework forces them; collaborators through constructors; primary
  constructors storing into _fields; one type per file; tunable values in an options class registered in SholtoOptions,
  with a test pinning its defaults; interfaces for collaborators only. Layers: Interface.* -> Data only; App.* -> Data and
  App.*; the architecture tests enforce it.
- Rust: stable toolchain pinned by rust-toolchain.toml; `cargo fmt`, `cargo clippy` with the workspace deny list, `cargo test`
  and `cargo deny check` must pass; no new crate without the integrator's yes; sholto-dsp is no_std with no allocator and
  forbids unsafe.
- If the graphify tools (query_graph and friends) are available, call query_graph before the first grep or file read.
- Run the full test suite once, at the end, and put pass/fail counts in the commit body. Where NuGet is blocked, run
  `gh workflow run ci.yml --ref <your branch>` and wait for it instead.
- No CHANGELOG line unless your brief says so: nothing here is visible to a DJ yet.
- Plans and logs live only on feat/rust-engine under docs/plans/rust-engine/. Read them with
  `git show origin/feat/rust-engine:docs/plans/rust-engine/<file>`.
- Finish by pushing your branch and reporting: what you did, the acceptance checks' results, and anything you could not do.
```

