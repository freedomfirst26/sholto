# Sholto: guide for agents

Sholto is a 2-deck DJ application for 64-bit Linux: .NET 10, AvaloniaUI 12, PipeWire, played on the Pioneer DDJ-FLX4.
The library is local and analysis runs offline. The Windows code is parked on branch `park/windows`.

This file holds only what no check can tell you. The rest is checked, and each failure says what to do (see
[Rules with a check](#rules-with-a-check)). Before you add a line here, try to write a check instead.

## Never

- **Never write a personal name**, the owner's or any contributor's, anywhere in this repository or on GitHub: code, comments,
  tests, docs, plans, CHANGELOG, commit messages, branch names, PR titles and bodies. Say "the maintainer" (decisions,
  approvals, hardware) or "the DJ" (how the app is used). A hook and the `privacy` workflow help, but they only know the
  names they were given.
- **Never push to `main`, merge into `main` or tag a final release.** Anything into `main` is a PR that the maintainer
  approves and merges: prepare it, print the commands, stop. Publishing (a release, the website, a post) and saying that
  something works on real hardware are the maintainer's too.
- **Be careful with processes.** It may be the DJ's own running app. Keep the PID of what you launch and kill
  only that; no `pkill` by name.
- **Never add a Claude co-author trailer** to a commit.
- **Never use the real music library or real file paths** in pictures, tests or docs: only the made-up songs.
- **Never delete `develop`**, or a branch with an open PR. Never commit to a branch after its PR has merged.

## Working

- Builds, tests, refactors and fixes run in cloud sessions. The desktop does only what needs the maintainer's PC: the live
  music library, audio hardware and the controller.
- `develop` is the integration and default branch. Cut `<type>/<topic>` from it (cloud sessions: `claude/*`), commit as you go.
- Land on `develop` by PR with a merge commit. Nobody reviews it and no CI runs, so do not wait. A desktop agent opens and
  merges its own PR, then deletes its branch and worktree; a cloud session does so only if its brief says to (`gh pr` is
  refused there: use `gh api`), and otherwise leaves its pushed branch to the desktop.
- CI runs only before `main`. For a risky change start it by hand: `gh workflow run ci.yml --ref <branch>`. Do not use it to
  find compile errors.
- Plans, specs and test logs live on the feature branch only, and come off before it lands.

```bash
dotnet build src/Sholto.Host/Sholto.Host.csproj               # the app; MainUI is a library and cannot run
dotnet run --project src/Sholto.Host/Sholto.Host.csproj
dotnet test --project tests/<name> -c Release                 # one project; narrow it with --filter-class "*DeckTests"
dotnet test --solution Sholto.slnx -c Release                 # everything (xUnit v3: --filter and --nologo do not work)
python3 tools/dev/check_fresh.py                              # is that build made from this source? Before any screenshot
python3 tools/ship/check_branch.py                            # is this branch ready to land?
```

## Shipping a feature (ship-feature)

Before the final push, in this order (the `ship-feature` skill has the details):

1. **Changelog**, for a change a DJ would notice: one or two plain lines in `CHANGELOG.md` under `## Unreleased`, in New,
   Improved, Fixed or Housekeeping. Not for refactors, tests or dev docs.
2. **Docs.** A new feature gets its bullet in `docs/features.md` and a few words in its row of the README's `## Features`
   table. A new shortcut or control also goes in the guide's keyboard table (`docs/README.md`). A new dependency the user
   must install goes in "What it needs" (`docs/install.md`) and in `SetupOptions` and `IRuntimeDependencies`. Write for someone
   who is not technical, and claim only what works.
3. **Pictures.** Something new on screen gets a scenario in `tools/Sholto.Interface.MainUI.Harness/DocScreenshots/`, never a
   shot by hand. Look at every picture before you use it.
4. Merge the latest `develop` in, run the full suite once, and put the pass and fail counts in the last commit.
5. `python3 tools/ship/check_branch.py` until it says ready. Base branch: `develop`.

## Where code goes

`Sholto.Interface.*` (screen, controller, keyboard, MCP) and `Sholto.App.*` (the headless core) never see each other. They
talk through `Sholto.Data`: Commands in ("do this"), Queries in ("I want to know"), Events out ("this happened"; a state event
is replayed to a late subscriber). `Sholto.Music` holds music arithmetic both sides use. `Sholto.Host` builds everything.

- The App owns every fact about the decks, cues and mixer. An interface may cache what Events told it and owns only what is on
  its own screen. A button, key or gesture becomes a Command inside its interface; lights are set from Events there too.
- The app thread is the UI thread, and the App assumes it: come back to it with `IAppThread`. The audio callback has its own
  real-time thread and must not allocate (tests measure it). Heavy drawing is worked out off the UI thread.
- A value a DJ or developer might change (a time, a threshold, a limit) goes in the options class of its area, not in the
  code. Maths, protocol numbers and XAML layout stay `const`.
- An interface is for a collaborator with behaviour. What is built once comes from an injected factory whose method names
  the recipe (`BeatgridFactory.None()`).

## Rules with a check

`dotnet test --project tests/Sholto.Architecture.Tests -c Release` checks the layers, statics, one type per file, namespaces,
primary constructors, factories, options (registered, read once, defaults pinned), messages, locks, analyzer and stage names,
theme colours, known traps, the changelog's shape, and every link, path and type named in a document. Never add to a
baseline or loosen a rule to get past it.

## Read when you need it

| For | Read |
|---|---|
| Any project: what it owns, its threads and flows | [docs/architecture/README.md](docs/architecture/README.md), then the layer's page |
| Drawing, themes, colours | [docs/architecture/interface-adapters.md](docs/architecture/interface-adapters.md#drawing-and-themes) |
| Seeing, hearing or driving the app on the maintainer's PC | [docs/developers.md](docs/developers.md#on-the-maintainers-pc) |
| Tests, the MCP tools, pictures, the installer, the website | [docs/developers.md](docs/developers.md) |
| A release | `.claude/commands/release.md` |

If the `graphify` MCP tools are there, call `query_graph` before the first grep on a question about the code, tell subagents to
do the same, and run `graphify update .` after changing code. Do not use its command line to query. No such tools: grep.

Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 
Planted filler. 