# GridTwin

**An interactive digital twin of a 110/20 kV high-voltage substation, built in Unity 6 for desktop and VR (OpenXR).**

Operators can walk the switchyard, operate breakers and disconnectors under real interlocking rules, and watch energization flow through the single-line topology. Simulated SCADA telemetry drives alarms and a protection relay that trips breakers on its own. The substation is not built by hand in the editor: it is loaded from a validated JSON description at runtime.

![Substation overview](docs/images/overview.png)

| Protection trip on a feeder overload | Transformer cooling failure |
| --- | --- |
| ![Protection trip](docs/images/protection-trip.png) | ![Transformer alarm](docs/images/transformer-alarm.png) |

## Why this project exists

Utility and industrial software teams are moving operator training, maintenance planning and remote inspection into 3D and VR. This repository shows the engineering side of that work, not just the visuals:

| Concern | How GridTwin handles it |
| --- | --- |
| **Domain correctness** | A pure C# domain assembly (no `UnityEngine`) models topology, switching, interlocks, telemetry, alarms and protection. It is fully unit tested. |
| **Data-driven scenes** | Substations come from JSON at runtime. The same build can show any layout without touching the editor. |
| **Security of imported data** | The import pipeline treats every file as untrusted: path policy, size limits, schema versioning, strict ID rules and numeric range checks. See [SECURITY.md](SECURITY.md). |
| **Safety logic** | Interlocks block unsafe operations, such as opening a disconnector under load, earthing a live conductor or closing onto an earth. Protection trips bypass them, as real relays do. |
| **Quality** | 100+ automated tests: Edit Mode for the domain and import, Play Mode for the running scene. |
| **Release engineering** | GitHub Actions runs the tests, builds a Windows player on every push and publishes a versioned, checksummed release on every `v*` tag. |
| **XR without lock-in** | OpenXR + XR Interaction Toolkit 3. It runs on Quest Link, Index and Vive, falls back to desktop automatically, and includes a headset-free XR simulator mode. |

## Features

- **Procedural 3D switchyard.** Gantries, busbars, breakers, rotating-blade disconnectors, earthing switches, CTs, VTs, surge arresters, power transformers, feeders, fence, control building and line towers. All of it is generated from the data model.
- **Live energization colouring.** 110 kV live is orange, 20 kV live is blue, dead is grey and earthed is green. Switch blades animate, and red/green indicator lamps show the switch position.
- **Switching with interlocks.** Every command is checked by pluggable `IInterlockRule`s. Blocked commands report the rule that stopped them. The panel shows an interlock preview before you operate.
- **Simulated SCADA.** A deterministic, seeded telemetry source models a daily load curve, voltage drop, load sharing between transformers and a first-order thermal model for transformer oil.
- **Alarms** with warning and critical levels plus hysteresis, so values near a threshold don't flap.
- **Protection relay.** Feeder overcurrent and transformer over-temperature trip the bay breakers after a pickup delay.
- **Fault injection.** You can inject a feeder overload, a transformer cooling failure or a line outage, then clear faults or reset the whole substation.
- **Switching log.** A time-stamped log of operator, protection and system commands.
- **Desktop and VR.** Orbit/pan/zoom with mouse picking on desktop. In VR: ray selection, trigger to operate, teleport, and a world-space control panel.

## Quick start

Requirements: **Unity 6000.3.10f1** (Unity 6.3 LTS) with Windows Build Support.

1. Clone the repository and open the folder in Unity Hub.
2. Open `Assets/GridTwin/Scenes/GridTwin.unity` and press Play.
3. Optional: **GridTwin > Run Project Setup** regenerates the scene, materials, URP and XR settings from code.

Pre-built Windows players are attached to every [release](../../releases).

### Controls

| Desktop | Action |
| --- | --- |
| Left click | Select equipment |
| Double click / `Space` / `Enter` | Operate the selected switch |
| Right mouse drag | Orbit |
| Middle mouse drag | Pan |
| Wheel | Zoom |
| `W` `A` `S` `D` / arrows | Move |
| `F` | Inject the default fault on the selected equipment |
| `O` | Toggle a line outage on the selected infeed |
| `C` / `R` | Clear faults / reset the substation |
| `Z` / `Esc` | Focus on selection / deselect |

| VR (OpenXR) | Action |
| --- | --- |
| Grip on equipment | Select |
| Trigger on equipment | Operate |
| Thumbstick | Teleport across the gravel yard |
| Ray on the panel | Use the world-space control panel |

**No headset?** Start the player with `-xrsim` (or enable *Force XR Simulator* in `GridTwinSettings`). That runs the full VR rig with the XR Interaction Simulator, driven by mouse and keyboard.

### Command line

| Argument | Effect |
| --- | --- |
| `-xrsim` | Start in XR simulator mode |
| `-screenshot <file.png>` | Capture a screenshot after start-up and quit (used for these docs) |
| `-screenshotSelect <id>` | Select equipment before capturing |
| `-screenshotFault <id>` | Inject that equipment's default fault before capturing |
| `-screenshotDelay <seconds>` | Wait before capturing (default 3) |

## Architecture

```mermaid
flowchart LR
    subgraph Data
        JSON[(substation.json)]
    end
    subgraph Domain["GridTwin.Domain (pure C#, no UnityEngine)"]
        IMP[Importer + Validator + FilePolicy]
        MOD[SubstationModel]
        TOP[EnergizationAnalyzer]
        SW[SwitchingService + IInterlockRule]
        TEL[ITelemetrySource]
        ALM[AlarmEvaluator]
        PRO[ProtectionRelay]
        SES[TwinSession]
    end
    subgraph Runtime["GridTwin.Runtime (Unity)"]
        BOOT[GridTwinBootstrap]
        VIEW[SubstationViewBuilder + EquipmentView]
        PRES[SubstationPresenter]
        UI[TwinPanel desktop + world space]
        INP[DesktopPicker / XrEquipmentInteraction]
        XR[XrModeController]
    end
    JSON --> IMP --> MOD
    MOD --> TOP
    SW --> TOP
    SES --> TEL --> ALM
    TEL --> PRO --> SW
    BOOT --> SES
    BOOT --> VIEW
    SES -- events --> PRES --> VIEW
    INP --> SW
    SES --> UI
    XR --> INP
```

- **Domain** has no engine references, so it compiles and tests without Unity's runtime and can be reused in a server or a headless simulator.
- **Runtime** is a thin layer: a composition root, views that only render state, and input adapters that turn clicks and controller rays into domain commands.
- State changes flow one way: `command → domain → event → presenter → view`.

More detail: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md). Data format: [docs/DATA_FORMAT.md](docs/DATA_FORMAT.md).

## Project layout

```
Assets/GridTwin/
  Scripts/Domain/      Model, Topology, Switching, Telemetry, Alarms, Protection, Import, Session
  Scripts/Runtime/     Config, Core, View, UI, Interaction, Platform
  Scripts/Editor/      Project setup and build commands
  Tests/EditMode/      Domain, import security and scenario tests
  Tests/PlayMode/      Scene, view and interaction tests
  Settings/            GridTwinSettings, EquipmentVisualCatalog, URP assets
Assets/StreamingAssets/Substations/demo_110_20kv.json
.github/workflows/     CI (tests + build) and tagged releases
```

## Tests

Run them from **Window > General > Test Runner**, or headless:

```powershell
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results-editmode.xml
Unity.exe -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults results-playmode.xml
```

What is covered:

- energization, earthing and source loss
- each interlock rule
- the switching service contract
- telemetry determinism and faults
- alarm hysteresis
- protection pickup and delay
- the import pipeline against path traversal, oversized files, malformed JSON, bad IDs, NaN/Infinity and out-of-range values
- full operating scenarios on the demo substation (line maintenance isolation, transformer outage with load transfer, protection trips)
- Play Mode checks that the running scene, views, XR interactables and UI stay in sync with the domain

## Continuous integration

| Workflow | Trigger | What it does |
| --- | --- | --- |
| `ci.yml` | push to `main`, pull requests | Edit Mode and Play Mode tests (results published as checks), then a Windows build uploaded as an artifact |
| `release.yml` | tag `vX.Y.Z` | Tests, a versioned Windows build, and a zip + SHA-256 published as a GitHub release |

The workflows use [GameCI](https://game.ci). Add the repository secrets `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` ([activation guide](https://game.ci/docs/github/activation)).

## Roadmap

- Live telemetry adapters behind `ITelemetrySource`: MQTT and OPC UA, for example from a PLC or an IEC 61850 gateway
- Multi-user sessions, with a trainer and trainees in the same yard
- Guided switching programs with step validation for operator training
- Import from CAD/BIM (IFC) and single-line diagrams
- Hand tracking and passthrough mode on standalone headsets

## License

[MIT](LICENSE)
