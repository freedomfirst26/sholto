# Interface adapters

Part of the [architecture overview](README.md).

What the DJ touches: the window, the DDJ-FLX4 and the keyboard, plus an optional socket through which Claude Code can do the same. These projects only send Commands and Queries and listen for Events on the bus. They never call the core directly.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Interface.MainUI`](../../src/Sholto.Interface.MainUI/README.md) | The Avalonia UI library: views, view models, custom-drawn controls, themes. Implements `IAppThread` and `IFrameClock` over the Avalonia dispatcher. |
| [`Sholto.Interface.Keyboard`](../../src/Sholto.Interface.Keyboard/README.md) | Key input: keyboard gestures and their translation to Commands. |
| [`Sholto.Interface.Controller`](../../src/Sholto.Interface.Controller/README.md) | DDJ-FLX4 MIDI in and out over ALSA raw MIDI: `AlsaRawMidi`, `MidiManager`, the gesture recognizer, `GestureCommandTranslator` (gesture to Command), and `ControllerFeedback` (LEDs). |
| [`Sholto.Interface.Controller.Mappings`](../../src/Sholto.Interface.Controller.Mappings/README.md) | Per-device MIDI mappings, bytes to `ControllerEvent` and lights back to bytes: `ControllerMappingCatalog`, the `DdjFlx4/` mapping and the experimental `Ddj400/` one ([devices.md](../devices.md)). |
| [`Sholto.Interface.Faceplate`](../../src/Sholto.Interface.Faceplate/README.md) | The on-screen controller guide: overlay, view models, device-agnostic parts. Joined to the Controller by gesture name only. |
| [`Sholto.Interface.Faceplate.Devices`](../../src/Sholto.Interface.Faceplate.Devices/README.md) | Per-device faceplate layouts (`DdjFlx4/`): the drawing and the guide JSON. |
| [`Sholto.Interface.Mcp`](../../src/Sholto.Interface.Mcp/README.md) | The MCP adapter: a per-user Unix socket whose requests become Commands and Queries; on by default, with a switch in Settings. |

## Project references

- `Sholto.Interface.MainUI` references Data, Music, Interface.Keyboard, Interface.Controller, Interface.Controller.Mappings, Interface.Faceplate, Interface.Faceplate.Devices (plus Avalonia packages).
- `Sholto.Interface.Keyboard` references Data (plus Avalonia, for `Key` and input types).
- `Sholto.Interface.Controller` references Data (no Avalonia).
- `Sholto.Interface.Controller.Mappings` references Interface.Controller (reaches Data through it; no Avalonia).
- `Sholto.Interface.Faceplate` references Data (plus Avalonia).
- `Sholto.Interface.Faceplate.Devices` references Interface.Faceplate (plus Avalonia).
- `Sholto.Interface.Mcp` references Data, Music (plus Microsoft.Extensions.Options; no Avalonia and no MCP SDK).

## Threads and processes

The main process. A raw-MIDI reader task, and the UI thread. With the AI assistant switch on, also the thread pool, for the MCP socket.

- `Sholto.Interface.MainUI`: The UI thread. Heavy visuals compute off-thread and post back to it.
- `Sholto.Interface.Keyboard`: The UI thread (Avalonia key events).
- `Sholto.Interface.Controller`: A raw-MIDI reader task reads bytes; `ControllerInput` posts its drain onto the UI thread. LED output is driven by bus events.
- `Sholto.Interface.Controller.Mappings`: MIDI in is translated on the reader task, inside `MidiManager`; lights are rendered on the UI thread.
- `Sholto.Interface.Faceplate`: The UI thread.
- `Sholto.Interface.Faceplate.Devices`: The UI thread.
- `Sholto.Interface.Mcp`: The thread pool accepts connections, reads and writes the socket, and decodes and encodes JSON. Every tool call, Command, Query, event handler and reply runs on the UI thread. Nothing runs on the audio thread.

The other end of the socket is a separate process, `sholto-mcp` ([`Sholto.McpBridge`](../../src/Sholto.McpBridge/README.md)). Claude Code starts it and speaks MCP to it over standard input and output; it relays each request to the socket. It references no Sholto project, and the tools' names, schemas and behaviour all live in the adapter.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A. Controller to deck to audio.** Jog, pad or fader moves; MIDI bytes arrive at `AlsaRawMidi` and `MidiManager` turns them into a `ControllerEvent` with the connected device's mapping (both on the reader task); `ControllerInput` posts its drain to the UI thread; there `GestureRecognizer` and `GestureCommandTranslator` make a Command; `DataBus.Send` hands it on. Back out: deck Events on the bus reach view models and `ControllerFeedback` (LEDs over MIDI).
- **Held controls.** `HeldControls`, inside `ControllerInput`, keeps the release every held control still owes (SHIFT, platter touch, CUE, hot cues, pad effects, browse knob). When the device drops out, or the guide opens, it plays them all back, so a device mapping never keeps held state of its own.
- **B (UI side).** Library rows and analysis progress arrive as Events and update the track list.
- **An MCP tool call** (only with the AI assistant switch on):
  1. `sholto-mcp` connects and writes one JSON line. `SocketEndpoint` reads it on the thread pool and `WireCodec` decodes it.
  2. `ToolRunner` posts the call to the UI thread through `IAppThread` and waits for the answer off it, for at most 45 seconds.
  3. On the UI thread the tool checks its arguments and `AppSnapshot` (the last value of each state Event, whoever caused it), then sends ordinary Commands on the bus.
  4. The bus never says whether a Command worked, so the runner looks at the snapshot on the frame clock: first after two ticks, then on each tick until the state the tool waits for is there or its time is up.
  5. `ToolReplies` writes the state as it is now, or an error saying what did not happen, and the endpoint sends it back as one JSON line.

The `screenshot` tool is the one Query answered by another interface: `MainWindowCapture` in MainUI, registered, like the tool itself, only with the environment switch `SHOLTO_ASSISTANT_SCREENSHOTS=1`. The compositor draws the window on its render thread; the PNG is encoded and written on the thread pool.

## Drawing and themes

- **Heavy pictures** (waveform peaks, EQ colours) are worked out on a background thread and posted to the UI thread, then drawn on the render thread.
- **A custom control** draws in `Render(DrawingContext)`, gives its size in `MeasureOverride`, and asks to be drawn again with `AffectsRender` or `InvalidateVisual`. Use plain `DrawingContext` calls. The main waveform's `WaveformBlitOperation` is the one Skia draw operation: others did not show up in nested layouts.
- **An Avalonia `Grid` does not clip** a child to its cell, and a later child paints over an earlier one, also across rows. If a control has a size and claims to be visible but is not on screen, look for a later one on top of it. F12 opens DevTools in a Debug build.
- **Colours** come from the theme: a theme's JSON, then `Themes/defaults.json`, then what `WaveformPaletteFactory` and `MinimapPaletteFactory` derive from the core colours. A new key is optional and gets its default in `defaults.json`, not in every bundled theme. The keys are described in the comment of `SholtoThemeFactory`; named waveform presets are in `Themes/waveform-presets.json`; a user's own themes are in `~/.config/sholto/themes/` ([themes.md](../themes.md)).
- In XAML use the `{DynamicResource Sholto…}` brushes, which `MainWindow` publishes from the current theme. A control takes its colours from its `Palette` property and draws nothing until that arrives. See-through versions are made in code with `WithAlpha`, not stored as keys.
- The drawing of the real controller (`DdjFlx4Colors.axaml`) is not theme data and keeps its own colours.

## Known layering exceptions

- `Sholto.Interface.Keyboard` references Avalonia (for key types). The architecture test `NonUiInterfaceAssemblyReferencesNoAvalonia` checks only Controller, Controller.Mappings and Mcp.
- `Sholto.Interface.MainUI` references its sibling adapters: Controller, Controller.Mappings, Keyboard, Faceplate and Faceplate.Devices.
- `Sholto.Interface.Controller.Mappings` and `Sholto.Interface.Faceplate.Devices` have no test project of their own.
