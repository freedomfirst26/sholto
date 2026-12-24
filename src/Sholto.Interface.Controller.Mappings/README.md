# Sholto.Interface.Controller.Mappings

Controller gesture to Command mappings: `ControllerMappingCatalog`, the `DdjFlx4/` mapping, the experimental `Ddj400/` mapping (never tried on a real unit), and `Shared/`, the few pieces both use.

- **Depends on:** Interface.Controller (reaches Data through it; no Avalonia).
- **Runs on:** The UI thread. It holds mapping tables and runs inside the recognizer step.
- **Layer:** [Interface adapters](../../docs/architecture/interface-adapters.md), part of the [architecture overview](../../docs/architecture/README.md).
