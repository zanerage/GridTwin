# Architecture

## Assemblies

| Assembly | References | Purpose |
| --- | --- | --- |
| `GridTwin.Domain` | none (`noEngineReferences`) | Model, topology, switching, telemetry, alarms, protection, import and session |
| `GridTwin.Runtime` | Domain, Input System, XR Interaction Toolkit, XR Management, uGUI | Composition root, views, UI, desktop/XR input |
| `GridTwin.Editor` | Runtime, URP, XR Management, OpenXR | Reproducible project setup and build commands |
| `GridTwin.Tests.EditMode` | Domain, Runtime | Unit and scenario tests |
| `GridTwin.Tests.PlayMode` | Domain, Runtime, XRI | Scene integration tests |

Domain code cannot reference Unity, and the compiler enforces this. Everything safety-relevant can therefore be tested in milliseconds, and the same logic could run in a headless training server.

## Domain

### Model

`SubstationModel` is an immutable graph of `Equipment` nodes and undirected `Connection`s. Only switch states and infeed availability change at runtime. Those changes go through `SwitchingService`, which is the single writer.

### Topology

`EnergizationAnalyzer` runs a breadth-first search from every available `Infeed` through conducting equipment:

- breakers and disconnectors conduct only when closed;
- earthing switches never conduct;
- everything else always conducts.

The earthed set is a second search, starting at the neighbours of each closed earthing switch. `HasEarthFault()` is true when a node is both energized and earthed. The interlocks exist to make that impossible.

### Switching and interlocks

```
SwitchCommand ──► SwitchingService.Execute
                    ├─ unknown id / not a switch / no change → result
                    ├─ origin == Operator → every IInterlockRule.Evaluate
                    │      └─ first Blocked verdict → result (logged)
                    ├─ apply state → log → recalculate energization
                    └─ events: CommandProcessed, EnergizationChanged
```

| Rule | Blocks |
| --- | --- |
| `DisconnectorOffLoadRule` | Operating a disconnector while a breaker in the same bay is closed |
| `EarthingSwitchDeadConductorRule` | Closing an earthing switch onto an energized neighbour |
| `CloseOntoEarthRule` | Closing a breaker or disconnector while an earthing switch in its bay is closed |

Rules are injected, so adding a new rule (for example a busbar coupler rule) needs no changes to the service. Commands with origin `Protection` skip operator interlocks, just as a relay's trip coil does not wait for the operator's HMI.

### Telemetry, alarms and protection

`TwinSession.Tick(deltaSeconds)` collects time and produces a frame at a fixed interval:

1. `ITelemetrySource.Next(time, energization)` returns a `TelemetryFrame`.
2. `AlarmEvaluator.Evaluate(frame)` raises, escalates, downgrades or clears alarms with hysteresis.
3. `ProtectionRelay.Evaluate(frame)` counts consecutive frames over a threshold and trips the bay breakers.
4. `FrameProduced` is raised for the UI.

`SimulatedTelemetrySource` is deterministic for a given seed:

- Feeder current follows a daily sine curve with small noise.
- 20 kV power is shared across the transformers that are live.
- 110 kV power is shared across the live infeeds.
- Transformer oil follows a first-order lag towards `ambient + rise × loading²`. A cooling failure adds +100 °C.

To use real data, replace it with an `ITelemetrySource` that reads MQTT or OPC UA. Nothing else changes.

### Import

```
file name ─► SubstationFilePolicy (name only, .json, resolved inside root)
          ─► size check (≤ 1 MiB) ─► read text
          ─► IJsonDeserializer (JsonUtility in Unity)
          ─► SubstationValidator (schema, IDs, types, ranges, references)
          ─► SubstationMapper ─► SubstationModel
```

Every step returns a `ValidationReport` instead of throwing, so the UI can show exactly what is wrong with a file.

## Runtime

| Component | Responsibility |
| --- | --- |
| `GridTwinBootstrap` | Composition root: load, build the session, view, presenter, input and panels |
| `SubstationViewBuilder` / `EquipmentModelFactory` | Procedural geometry per equipment type, conductors, yard, fence, building |
| `EquipmentView` / `ConnectionView` | Render state only: colour via `MaterialPropertyBlock`, blade animation, selection and alarm pulse |
| `SubstationPresenter` | Subscribes to domain events and pushes state to views |
| `TwinPanel` | Details, interlock preview, telemetry, alarms, switching log and command buttons, used both as a screen overlay and in world space |
| `DesktopCameraController` / `DesktopPicker` | Orbit camera, picking and keyboard shortcuts |
| `XrEquipmentInteraction` | Adds `XRSimpleInteractable` to each piece of equipment and a `TeleportationArea` to the yard |
| `XrModeController` | Chooses desktop, XR or XR simulator at start-up |

Views never change the domain directly. Input adapters call `TwinCommands`, which calls the domain. The domain raises events, and the presenter updates the views.

## Rendering

The project uses URP with one Lit material per surface type. Per-instance colours go through `MaterialPropertyBlock`, so all equipment shares 10 materials and the SRP batcher stays effective. Meshes are Unity primitives built at runtime, which keeps the repository free of binary art.
