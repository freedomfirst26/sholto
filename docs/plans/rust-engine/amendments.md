# Changes to the plan, and the state of the work

These override `plan.md` where they differ.

1. **Everything stays on `feat/rust-engine`.** The maintainer asked for the whole build on the branch, to try it on his PC later. Nothing from this work lands on `develop` or `main`, including the C#-only packages the plan sends to `develop`.
2. **The gate was not run first.** The maintainer chose to build and then test. G0 and G1 are still built, so the measurements and the trial happen together.
3. **Default unchanged.** The C# engine stays the default; the Rust one is chosen by a setting.
4. **Workflows.** GitHub only starts a manually triggered workflow whose file is on the default branch. `ci.yml` is there, and a run with `--ref <branch>` uses that branch's copy, so new checks go in `ci.yml` as jobs, not in new workflow files. `native-probe.yml` becomes a job in `ci.yml`.
5. **Wave 1 runs seven jobs at once.** `native/probe/` (G1) is a standalone crate with its own empty `[workspace]` table and its own copy of what it needs; `native/Cargo.toml` belongs to W1-C and lists `probe` under `exclude`. G1 owns `native/probe/**` and `native/vendor/miniaudio/**` only; W1-C adds the probe's CI job to `ci.yml`.
6. **Work branches** are `feat/rust-engine-<package>`, cut from `feat/rust-engine`. The integrator merges them. Workers do not open pull requests or merge.
7. **Vectors before the seam.** W1-X's tool merges before W1-A, and the vectors are exported before and after W1-A and compared.
8. **No test runs until everything is joined.** The maintainer asked for one large test and fix pass at the end. Workers write their tests with their code but do not run them; they only compile. For C#: `gh workflow run ci.yml --repo freedomfirst26/sholto --ref <branch> -f build_only=true`. For Rust: `cargo check --all-targets`, `cargo clippy`, `cargo fmt`. This overrides every "run the tests" or "test green" line in the plan and in `standing-rules.md`; those checks move to the final pass. Exporting reference vectors (W1-X) is not a test run and still happens, because the port is written against them.
9. **Gate row 4 was impossible.** A 5 ms period puts normal wake-ups about 5 ms apart, so "longest gap 5 ms or less" fails on a perfect PC. Three periods are buffered, 15 ms. New marks for the probe: build at 10 ms or less with no late wake-up; do not build over 15 ms or with any late one; in between, repeat once.
10. **Run E names the controller:** `./sholto-rt-probe --device DDJ-FLX4 --channels 4 --period-ms 5 --minutes 30`, so it measures the FLX4 and not the default output.
11. **Open before any pull request:** `miniaudio.h` carries its author's address, as published, so the privacy check reports it. The file stays unmodified. The maintainer decides whether vendored third-party files are exempt; nobody changes the check without that.
12. **Effect ids across the ABI** are the effect's position in the deck chain: 0 trim, 1 eq3, 2 echo, 3 roll, 4 crush, 5 trans, 6 reverb, 7 flanger, 8 filtersweep, 9 filter. Curve is 0 linear, 1 boolean unless the C# enum says otherwise; use the enum's own number.
13. **The effect table's ranges are not always enforced** by the C# effects (the EQ gain is not clamped). Port what the class does, not the table's range.
14. **Standing mandate.** The maintainer is away and asked for best-guess decisions that keep the build moving. Decisions made for him are listed here with the reason.
15. **G0: the system report stays as it is.** The longest stop is in the log line only. Showing it in the report touches the bus and the screens, and the log is what the gate reads.
16. **G0: load-stall cannot show the listener's cost,** because Bench never starts the reporter. Final pass: compare late callbacks in the real app with timing on and off instead.
17. **Wave 2 starts before wave 1 ends.** It needs only the Rust skeleton, the arithmetic findings and the vector format, all merged. The vectors themselves arrive later; tests are written against the format and skip with a clear message only while the vector folder is missing. The final pass must run them for real: a skipped vector test counts as a failure there.
18. **Port notes** go in `docs/plans/rust-engine/port-notes/<package>.md`, one file per package, instead of one shared `PORT-NOTES.md`.
19. **Oldest Linux: glibc 2.31** (Ubuntu 20.04, Debian 11). The maintainer was not here to choose; this is the widest reach that costs nothing extra to build.
20. **Maths comes from the system library, through `sholto-dsp::maths`,** not the `libm` crate the plan named. Measured: `libm` differs from .NET in up to 14% of inputs, the system library in none. The module is the only place in the crate that can name `std`, so an allocation elsewhere still fails to compile. With this, level C units should aim for level A on one machine; the tolerance stays C because another C library may round differently.
21. **Varispeed must be bit-identical (level A),** since W1-B reached it with a scalar copy.
22. **Denormals: as today, in both places.** On the sound card thread the C# engine already runs with flush-to-zero and denormals-are-zero, because miniaudio sets them; W3-N2 keeps that. Offline rendering (`sh_render` from a test or the CLI) runs without them, like today's offline renders, so the bit-for-bit comparison is like for like. `sh_render` itself never touches the CPU's flags.
23. **Percentiles for the timing summary** are worked out on the C# side (W3-N3) from the histogram snapshot, reusing `CallbackTimingSnapshot`.
24. **A known oddity is kept.** With an effect mix other than 1, the trans gate works out each 256-frame piece from the same playhead, so its timing inside a buffer is slightly off. The C# does it, so the Rust does too: the trial is about hearing no difference. Note it as a bug for both engines later.
25. **Accepted from W1-C:** `serde_json` as a test-only crate; the licence exception for `unicode-ident` (build time only); the two third-party CI actions, pinned to a commit by W3-P; `stable` in `rust-toolchain.toml` with CI on 1.97.0; a text search that stops allocating types and `std` outside `maths.rs`, in place of the no-`std` target build. The compiler still refuses a plain `Vec`.
26. **The time-per-block limit and the denormal timing test** (plan section 5) belong to W4-V3.
27. **The vectors are not committed; GitHub makes and uses them.** This workspace may not download from GitHub's artifact storage, and that limit is not worked around. Instead a CI job exports the vectors and the `native` job, on GitHub, reads them while testing. The same run exports from the commit before the seam (`c8a67abb`) and from the current code on one machine and fails if a byte differs, which is the before and after check for W1-A. W3-X's reference renders work the same way. This replaces "vectors committed" in the plan; amendment 17's rule stands: a missing vector folder in the final pass is a failure.
28. **Handing over to stems while the deck is not playing:** W3-N1 calls `switch_to_stems` and then `read` with an empty buffer, which performs the handover at once, as the C#'s `HandOverTo(next, now: true)` does. No signature change.
29. **Wave 3 starts on the pushed C interface and seam** while their authors finish checking. The interface is frozen (`frozen/abi.md`). A separate reviewer reads the seam, because it is the one change to today's engine that nobody else has compared.
30. **`devices` in the CLI** is written by W3-N1, which owns the CLI, calling what W3-N2 provides through the C interface.
31. **A speed pass, W4-V5, after the same-sound run.** The maintainer asked for the Rust engine to be as fast as possible. It times each unit and a full four-deck block against the C# engine on one machine, then makes the slow ones faster (explicit vectors, less copying) with the output bits unchanged. The target is the longest pause first, then the average. No multiple is promised: the C# already runs vector code, and the earlier measurement found a gap of 1.2 to 3.7 times.
32. **Every existing sound test gets a Rust equivalent (W4-T).** The maintainer asked for it. A table lists each C# test that covers code with a Rust copy, and its Rust test or the reason there is none (it tests C# that stays). Rust conventions: unit tests in a `tests` module beside the code, behaviour tests in `tests/`, tables of cases as plain loops or small macros with a named case, `proptest` for ranges, `criterion`-style timing only in the speed pass. No C# test is removed while the C# engine exists.
33. **Ownership:** `engine_hooks.rs` belongs to W3-N1 and `device_hooks.rs` to W3-N2. Effect curve numbers are the C# enum's: 0 linear, 1 logarithmic, 2 boolean (corrects amendment 12).
34. **The seam passed an independent review:** no change in sound or behaviour found. One test gap to close before the final pass: nothing proves that the real `SoundFlowDeckPlayback.SetLoop` builds the loop tail (the tests' stand-in does it itself). W4-V4 adds that test, in C#.
35. **A sound card runs at 48000 Hz only.** The engine refuses to start one at another rate, which would play at the wrong speed. Other rates still work for offline renders.
36. **No silent fallback for the sound card.** With no sound system, or a name that is not there, starting fails and the C# side (W3-N3) decides: it tries the default device, as today, and otherwise tells the DJ.
37. **After a stop and start,** the first callback gap must not count the stopped time (W3-N1 resets the timing when the thread id changes).
38. **W3-N3 also owns** `AppStackFactory.cs`, `SholtoStack.cs`, one new notice in `Sholto.Data` if no existing one fits, and its own additions to the architecture tests. The plan had missed that the engine is chosen in `AppStackFactory`. With the C# engine selected, what is built and its order must not change.
39. **CI for the comparison:** a `vectors` job exports from this commit and from `c8a67abb` on one machine and fails on any difference; `native` reads the result when it tests, and fails if a comparison says its data is missing. Exporting also happens on compile-only runs: it is not a test run, and it is what proves the seam.
40. **Before this branch ever merges into `develop`:** drop the export from `c8a67abb`, and decide whether `native` should be a required check, because a failing `native` no longer stops `build-and-test`.
41. **A seek past the end lands on the last frame.** The unit clamps to the track's length, as the C# provider does, but SoundFlow's player clamps to one frame less before it gets there, and what the DJ hears is that. The engine's deck layer (W3-N1) clamps to `length - 2`; the unit stays as it is.
42. **End of track** is one event per block in which a deck started playing and ended stopped, `playing` becomes 0, and PLAY pressed again at the very end counts again, as recorded from the C# engine.
43. **`set_speed` is also the trans gate's tempo speed** when it comes from a script; in the app W3-N3 keeps the gate on the tempo fader's speed, never a scratch's, as `SetTempoSpeed` asks.
44. **One call added to the C interface:** `sh_deck_set_tempo_speed`. The trans gate follows the tempo fader, never a scratch, and `sh_deck_set_speed` carries both. W3-N1 adds it; the version stays 1, because nothing has shipped.
45. **A real song through both engines (W4-S).** The maintainer asked for it. Besides the short scripts, a few minutes of real music (CC0) go through both engines with the same moves: tempo, key lock, scratch, loop, EQ, filter, each effect, stems, both decks mixed. The result is a table of the largest and average difference, and a pair of files he can listen to.
46. **W4-V2 and W4-V3 start before the engine is finished:** they are written against the frozen interface and compiled, and run only in the final pass. The setting in the app (W5-T) follows W3-N3. Until the maintainer has tried the engine, it gets no line in the README, the CHANGELOG or the features page.
47. **Two interface tests were written against the empty engine** and expected a lent buffer back at once. The real engine keeps it until an unload or a new track, which is right; the tests now say so.
48. **The echo's tempo rule lives in the engine:** it takes the deck's tempo when switched on and follows it only while on, as `DeckMixer` does in C#. So `includeEcho` needs no place in the interface.
49. **The comparison is prepared before the engine switch is finished:** the CI job for the 44 scripts (W4-V1) and the real-song script (W4-S) need only the finished engine and the C# script player. They are run in the final pass.
50. **An impossible tempo (over 100,000 BPM, or not a number) counts as unknown**, so the effects use their default. The C# engine would throw there; the app never sends one. Found by reading in W4-V2.
51. **A refused "start recording" keeps the recording made so far.** The first version cleared it before knowing the order would be taken. Found by W4-V2.
52. **An odd loop end stops the deck in both engines.** The app only sends even positions, so it stays as it is and goes on the list of oddities for the maintainer.
53. **The fuzz job runs on every test run of the branch for now.** Whether it should also run before a release is the maintainer's call, before this branch merges.
54. **The soak needs a sound thread that .NET cannot stop.** A thread started from C# waits for the garbage collector after every call into Rust, so it would measure the pause it is there to rule out. The engine gets two test-only calls, `sh_test_loop_start` and `sh_test_loop_stop`, which run it on a plain Rust thread at the block's pace. They share the device's rules: one sound thread at a time.
55. **The setting in the app wins only when the environment variable is absent.** `SHOLTO_AUDIO_ENGINE` stays for tests and for getting out of trouble. A change takes effect at the next start, as swapping engines under a playing deck is not worth the risk in a trial.
56. **After a crash on the Rust engine, or a start that never ended properly, the next start uses the C# engine once** and says so. A power cut counts too, as a crash in the library may leave no trace.
57. **First measurements** (four decks on stems, this cloud machine, `langbench/both`): longest wait between blocks with .NET busy 144 and 162 ms in C#, 6.4 and 4.8 ms in Rust; late blocks 7 and 8 against none; processor 5.2 % against 4.3 %, with every effect 6.3 % against 4.5 %. Before the speed pass.
58. **First runs.** 40 of 44 scenarios matched bit for bit at once; the other four and part of the song came from one constant in the EQ (`0.7071068f` is one float above `1/sqrt(2)`). With it, 44 of 44 and all 172 seconds of the song are identical, on this machine. Five Rust tests failed and all five expected something the C# does not do; they were corrected to the C#'s behaviour, none loosened except that a filter's tail below 1e-16 may differ with the buffer length.
59. **A click hides in the C# seek fade at buffers under 256 frames** (`tests/golden-corpus/results/oddities.md`). Copied, not fixed: both engines get the fix together, before the delay is ever lowered that far.
60. **A dying tail is slow only offline.** Without the processor's flush-to-zero a tail block took 8 times a loud one (188 against 23 us, still 7 % of the time there is). On a sound card flush-to-zero is on, as in the C# engine, and that is where the limit is now measured. The effects are not changed: adding flushes would break the bit-for-bit match.
61. **The trial is `docs/plans/rust-engine/trial.md`**, with a fixed mix (`tools/mcp-demo/two_deck_mix.py`) the maintainer can run on each engine and only listen to.
62. **The speed pass** (`port-notes/w4-v5.md`): key lock, reverb and the stretched read are faster, with every output bit the same. The stretched read uses the `wide` crate, a safe wrapper of the processor's vectors, so `sholto-dsp` still forbids `unsafe`. It brings two small libraries into the sound code; the maintainer may prefer without, at 30 to 45 % more time in that one loop.

## State

| Package | State |
|---|---|
| G1 | merged; never run on a sound device; the glibc 2.31 build not tried |
| G0 | merged; compiles; its tests wait for the final pass |
| W1-E | merged; compiles; its test waits for the final pass |
| W1-B | merged; compiles; scripts never rendered yet |
| W1-C | merged; compiles on CI, with the probe for glibc 2.31 |
| W1-X | merged; exports on GitHub twice with equal bytes (22 units, 9 MB); contents not looked at |
| W4-V2 | merged; compiles; two faults it found are fixed; not run |
| W4-T | merged; every C# sound test has a Rust equivalent, a reason to stay in C#, or a place in the speed pass; not run |
| W1-A | merged; compiles; reviewed, no problem found; 253 vector files byte-identical before and after (run 51848070209) |
| W3-P | merged; compiles on CI; the library needs glibc 2.30 at most; `release.yml` and `install.sh` only read, not run |
| W2-R1, W2-R4 to R7 | merged; compared with the C# by a second reader; not run |
| W2-R2 | merged; compared with the C# by a second reader; not run |
| W2-R3 | merged; compared with the C# by a second reader; not run |
| W2-D | merged; compiles; the C# declarations compile alone; not run |
| W3-N2 | merged; compiles; reviewed; never run on a real card |
| W3-X | merged; all 44 scripts rendered twice on the C# engine with equal bytes |
| W3-N1 | merged; compiles; core read against the C#; not run |
| W3-N3 | merged; compiles; reviewed; `SHOLTO_AUDIO_ENGINE=native` picks the engine; not run |
