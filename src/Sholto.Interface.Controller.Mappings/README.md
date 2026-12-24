# Sholto.Interface.Controller.Mappings

Controller gesture to Command mappings: `ControllerMappingCatalog`, the `DdjFlx4/` mapping, one mapping per maker for the experimental devices (`PioneerDdj/`, `HerculesDj/`, `NumarkDj/`; none tried on a real unit), each fed with MIDI numbers by one options folder per device (`Ddj400/`, `DjControlInpulse300/`, `PartyMix/`, ...), and `Shared/`, the few pieces the mappings use in common.

DDJ-FLX4 <img src="../../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> · the seventeen others <img src="../../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> · [what the two mean](../../docs/devices.md)

- **Depends on:** Interface.Controller (reaches Data through it; no Avalonia).
- **Runs on:** The UI thread. It holds mapping tables and runs inside the recognizer step.
- **Layer:** [Interface adapters](../../docs/architecture/interface-adapters.md), part of the [architecture overview](../../docs/architecture/README.md).
