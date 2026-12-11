# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [0.1.0] - 2026-12-11

### Added
- Pure C# domain: substation graph model, energization and earthing analysis, and a switching service with pluggable interlock rules.
- Interlocks: disconnector off-load, earthing on dead conductors only, and no closing onto an earth.
- Deterministic simulated SCADA telemetry: load curve, load sharing between transformers, and a transformer thermal model.
- Alarms with hysteresis, plus a protection relay for feeder overcurrent and transformer over-temperature.
- Fault injection: feeder overload, transformer cooling failure and line outage.
- Secure JSON import pipeline with a file policy, size limits, schema versioning and validation.
- Demo 110/20 kV substation with 51 pieces of equipment, 2 lines, 2 transformers and 3 feeders.
- Procedural URP switchyard with live, dead and earthed colouring, animated switch blades and indicator lamps.
- Desktop controls with an orbit camera, picking and a SCADA-style overlay panel.
- OpenXR VR mode with XRI 3 ray interaction, teleportation, a world-space panel and an XR simulator mode (`-xrsim`).
- Edit Mode and Play Mode test suites.
- GitHub Actions CI and tagged release workflow.
- Command-line screenshot capture for documentation.
