# Storage

Part of the [architecture overview](README.md).

The SQLite library behind EF Core: analysis cache, settings, crates, markers, tags, set lists and detected vocals.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.Storage`](../../src/Sholto.App.Storage/README.md) | EF Core and SQLite persistence: `SholtoDbContext`, migrations, analysis stores, settings store, crates, markers, tags, set lists, detected vocals, backup. |

## Project references

- `Sholto.App.Storage` references App.Analysis, App.Library, App.Settings (plus EF Core SQLite).

## Threads and processes

The main process.

- `Sholto.App.Storage`: Whichever thread calls it: the UI thread for most services, the `sholto-bg-N` threads for analysis writes. SQLite runs in WAL mode.

## Conventions

- Ids are stored as lowercase text (`LowercaseGuidConverter`). An id written in another case is not found again, which once lost analysis between restarts.
- `SqlitePragmaInterceptor` sets WAL and a busy timeout on every connection, so several analysis writers can wait for each other. Shared cache mode brings the lock errors back.
- The library is `~/.local/share/sholto/library.db`. Migrations run at start-up, after a backup.

`DatabaseConventionsTests` and `BannedCodeTests` check the first two.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **B.** `BasicAnalysisStore` and `SqliteKeyAnalysisStore` write analysis through EF Core into SQLite; a later deck load reads it back.

Planted: [gone](gone.md), `src/Sholto.App/Gone.cs` and `PlantedTypeNobodyWrote`.
