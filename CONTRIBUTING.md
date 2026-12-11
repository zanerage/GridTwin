# Contributing

## Setup

1. Install **Unity 6000.3.10f1** with Windows Build Support.
2. Open the project. If the scene or settings are missing, run **GridTwin > Run Project Setup**.

## Workflow

- Branch from `main` and open a pull request. CI must pass (Edit Mode tests, Play Mode tests and a Windows build).
- Domain logic belongs in `GridTwin.Domain` and must not reference `UnityEngine`.
- Every behaviour change in the domain needs a test in `Tests/EditMode`. Changes visible in the scene need one in `Tests/PlayMode`.
- New interlocks implement `IInterlockRule` and are registered in `InterlockQueries.DefaultRules()`.
- New telemetry sources implement `ITelemetrySource`.

## Code style

- No comments: names and small methods carry the intent.
- Group class members with `#region` blocks.
- Give every serialized field a `[Header]` and a `[Tooltip]`.
- Shared configuration lives in ScriptableObjects (`GridTwinSettings`, `EquipmentVisualCatalog`).
- Components communicate through C# events. Views never mutate domain state.
- `.editorconfig` sets formatting.

## Releasing

1. Update `CHANGELOG.md`.
2. Tag `vX.Y.Z` and push the tag. The release workflow tests, builds and publishes the Windows zip with a checksum.
