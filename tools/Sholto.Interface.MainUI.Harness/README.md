# Sholto.Interface.MainUI.Harness

Dev-only MainUI harness: drives the real window with no screen through Avalonia.Headless (`ui`, `screenshot`).

- **Depends on:** Bench, Host, MainUI and most src projects (plus Avalonia.Headless).
- **Runs on:** Its own process; the headless Avalonia UI thread.
- **Layer:** [Dev tools](../../docs/architecture/dev-tools.md), part of the [architecture overview](../../docs/architecture/README.md).

Set lists are off, as in the app. `SHOLTO_HARNESS_SETLISTS=1` turns them on with made-up sets: click the target `SetLists` to
save them, then `Named:ShowSetListButton` to see one. `scenarios/set-list.json` takes the pictures, `scenarios/set-join.json` those of an open join.
Click `SetPlay:Armed` (or another stage, `SetPlay:ByHand/TookOver` with its reason) to see that set followed; load both decks first to see
the join on them too (a loaded demo song with a set song's title stands in for it, so the decks also show a join before anything plays). `scenarios/set-playing.json` takes those pictures.
`SHOLTO_HARNESS_WINDOW=1440x1100` gives the window that size.
