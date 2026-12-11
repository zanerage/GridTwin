# Security

GridTwin loads substation descriptions from files. Data like this often comes from other teams or tools, so the importer treats every file as untrusted input.

## Controls in the import pipeline

| Threat | Control | Code |
| --- | --- | --- |
| Path traversal or reading arbitrary files | Only bare file names are accepted. Separators, `..`, rooted paths and non-`.json` extensions are rejected, and the resolved full path must stay inside the data folder | `SubstationFilePolicy` |
| Memory exhaustion | The file size is checked before reading (1 MiB limit), with caps on equipment (2000) and connections (5000) | `SubstationLoader`, `ImportLimits`, `SubstationValidator` |
| Malformed or hostile JSON | Deserialization errors are caught and reported, never rethrown | `SubstationImporter` |
| Injection through identifiers | IDs must match `^[A-Za-z0-9_-]+$` (with a regex timeout), up to 64 characters | `SubstationValidator.IsValidId` |
| UI spoofing via control characters | Names that contain control characters are rejected | `SubstationValidator` |
| NaN/Infinity and absurd values | All numbers must be finite and within physical ranges | `SubstationValidator` |
| Broken topology | Unknown references, self-loops and missing sources are rejected | `SubstationValidator`, `SubstationModel` |
| Large error reports | At most 50 issues are reported, and the report is flagged as truncated | `ValidationReport` |

Each control has tests in `Assets/GridTwin/Tests/EditMode/ImportValidationTests.cs` and `FilePolicyTests.cs`.

## Operational safety logic

Interlocks run on every operator command, not only in the UI. A blocked command never changes state, and it is logged together with the rule that blocked it.

## Build and supply chain

- Package versions are pinned in `Packages/manifest.json` and `packages-lock.json`.
- CI runs the full test suite before every build. Releases ship with a SHA-256 checksum.
- Unity license material (`*.ulf`, `*.alf`) and `.env` files are git-ignored. CI credentials live only in repository secrets.

## Reporting a vulnerability

Please open a private security advisory on this repository (**Security > Report a vulnerability**) instead of a public issue.
