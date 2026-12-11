# Substation data format (schema version 1)

Substations are JSON files in `Assets/StreamingAssets/Substations/`. The file to load is set in `GridTwinSettings.substationFile`. Only a plain file name is accepted: no folders, no absolute paths, and the extension must be `.json`.

```json
{
  "schemaVersion": 1,
  "name": "Riverside 110/20 kV Substation",
  "equipment": [
    { "id": "L1_IN", "name": "Line North", "type": "Infeed", "bay": "L1", "voltageKv": 110, "x": -20, "y": 0, "z": 62, "ratedCurrentA": 1250 },
    { "id": "L1_CB", "name": "L1 breaker", "type": "CircuitBreaker", "bay": "L1", "voltageKv": 110, "x": -20, "y": 0, "z": 42, "state": "closed" },
    { "id": "BB110", "name": "110 kV busbar", "type": "Busbar", "voltageKv": 110, "x": 1, "y": 0, "z": 30, "length": 54 }
  ],
  "connections": [
    { "from": "L1_IN", "to": "L1_CB" },
    { "from": "L1_CB", "to": "BB110" }
  ]
}
```

## Equipment fields

| Field | Type | Required | Rules |
| --- | --- | --- | --- |
| `id` | string | yes | Unique. `A-Z a-z 0-9 _ -` only, up to 64 characters |
| `name` | string | no | Up to 128 characters, no control characters. Defaults to `id` |
| `type` | string | yes | One of the types below, case-insensitive. Numeric values are rejected |
| `bay` | string | no | Groups the equipment of one bay. Interlocks look for related devices inside a bay, or at direct neighbours when there is no bay |
| `voltageKv` | number | yes | 0.4 – 800 |
| `x`, `y`, `z` | number | no | Metres, within ±5000 |
| `rotation` | number | no | Degrees around Y |
| `length` | number | busbars | Metres, 0 – 1000 |
| `ratedCurrentA` | number | feeders | 0 – 10000. Feeders must have a value above 0 |
| `ratedPowerMva` | number | transformers | 0 – 2000. Power transformers must have a value above 0 |
| `state` | string | no | `open` or `closed` for switching devices. Empty means `closed` |

All numbers must be finite: `NaN` and `Infinity` are rejected.

## Equipment types

| Type | Conducts when | Notes |
| --- | --- | --- |
| `Infeed` | its source is available | An energy source. At least one is required |
| `Busbar` | always | Drawn along X with `length` |
| `CircuitBreaker` | closed | Can break load. Protection trips it |
| `Disconnector` | closed | Must not operate while a breaker in its bay is closed |
| `EarthingSwitch` | never | When closed, it earths its neighbours. Can only close on dead conductors |
| `PowerTransformer` | always | Telemetry for loading and oil temperature |
| `CurrentTransformer`, `VoltageTransformer`, `SurgeArrester` | always | Instrument and protection equipment |
| `Feeder` | always | An outgoing load. Telemetry for current and loading |

## Connections

`from` and `to` must refer to existing IDs. Self-connections are rejected, duplicates are ignored, and connections are undirected.

## Limits

| Limit | Value |
| --- | --- |
| File size | 1 MiB |
| Equipment items | 2000 |
| Connections | 5000 |
| Reported validation issues | 50 (the report is marked truncated beyond that) |

When validation fails, the twin shows an error screen listing each issue with its JSON path, for example `equipment[3].voltageKv`, and loads nothing.
