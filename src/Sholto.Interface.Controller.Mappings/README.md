# Sholto.Interface.Controller.Mappings

Controller gesture to Command mappings: `ControllerMappingCatalog`, the `DdjFlx4/` mapping, the `PioneerDdj/` mapping, which one options folder per experimental device (`Ddj400/`, `DdjSb3/`, ...; none tried on a real unit) feeds with MIDI numbers, and `Shared/`, the few pieces both mappings use.

DDJ-FLX4 <img src="../../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> · DDJ-400 <img src="../../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> · [what the two mean](../../docs/devices.md)

- **Depends on:** Interface.Controller (reaches Data through it; no Avalonia).
- **Runs on:** The UI thread. It holds mapping tables and runs inside the recognizer step.
- **Layer:** [Interface adapters](../../docs/architecture/interface-adapters.md), part of the [architecture overview](../../docs/architecture/README.md).
