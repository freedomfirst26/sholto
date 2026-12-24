# Host (composition root)

Part of the [architecture overview](README.md).

The only place that knows every layer. It builds and wires every layer once, at startup.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Host`](../../src/Sholto.Host/README.md) | The exe (assembly `Sholto`) and composition root: `Program`, `SholtoStartup`, `AppStackFactory` and the `*StackFactory`s, `SholtoOptions`, crash logging and the daily log file (`logs/sholto-<date>.log`, every `[Tag]` line UTC-stamped, 14 days kept). It keeps what the runtime prints to stderr when it dies and turns it into a crash log entry on the next start ([how](../../src/Sholto.Host/README.md)). |

## Project references

- `Sholto.Host` references 19 of the 23 other src projects (StemWorker and Setup only outside publish). `App.GpuPack` arrives through BeatTracking, `App.Setup` through Setup, and `Music` through App.
- It does not reference `Sholto.McpBridge` (the exe `sholto-mcp`), and must not. Claude Code keeps a bridge running, and a running program in the Host's build folder would hold files there and leave builds stale. The release publishes it as a separate step.

## Threads and processes

The main process, at startup.

- `Sholto.Host`: Starts on the main thread, then builds services on the UI thread once Avalonia is set up.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- It builds every object the flows pass through. It takes part in no flow at run time.
- **The MCP adapter** can be switched on and off while Sholto runs. `AppStackFactory` builds `AppStack.AssistantAccess` (`IAssistantAccessSwitch`, in `AssistantAccess/`), which handles `SetAssistantAccess`, creates the adapter from `IMcpAdapterFactory` when on, disposes it when off, saves the choice and publishes `AssistantAccessChanged`. It opens nothing until `SholtoStartup.InitializeServices` calls its `Start`, before the database opens. It starts with the saved choice, else `Features.Mcp` in `settings.json`, else on. While off there is no adapter: no socket and no subscriptions. `McpOptionsFactory` works out the socket path.

## Known layering exceptions

- `Sholto.Host` references `Sholto.StemWorker` and `Sholto.Setup`, which are exes. The references are for build order only and are dropped when publishing.
