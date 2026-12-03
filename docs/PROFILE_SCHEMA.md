# Profile Schema 1.0

Source of truth: `packages/profile-schema/profile.schema.json` (JSON Schema 2020-12) + semantic rules in
`packages/profile-schema/index.js` (`semanticErrors`). The Windows Agent re-implements the same rules in
`apps/windows-agent/src/Agent.Core/Profiles/ProfileValidator.cs`. Both are tested against the **same fixtures**
in `packages/profile-schema/examples/{valid,invalid}` so they cannot drift silently.

## Fields
| Field | Required | Rule |
|---|---|---|
| `schemaVersion` | yes | string, exactly `"1.0"`; anything else is rejected with a clear message |
| `profileId` | yes | `^[a-z0-9][a-z0-9-]{2,63}$` |
| `name` | yes | 1–100 chars, not blank |
| `description` | no | ≤ 500 chars |
| `createdAt`, `updatedAt` | yes | ISO 8601 with timezone |
| `occupations` | no | unique subset of `office, design, graphics, it` |
| `tier` | no | `essential, professional, advanced` |
| `platform` | yes | `{ "os": "windows", "architecture": ["x64" \| "arm64", …] }` |
| `items[]` | yes | ≤ 500 items |
| `items[].appId` | yes | `^[a-z0-9][a-z0-9._-]{0,63}$`, must be unique in the profile |
| `items[].resourceType` | yes | `desktop_app, web_service, chrome_extension, system_utility` |
| `items[].selected` / `install` | yes | booleans; `install=true` requires `selected=true` |
| `items[].options` | no | must be `{}` in 1.0 (reserved for adapter options) |

## Decisions (and why)
* **Closed schema** (`additionalProperties: false` everywhere). A field like `installerCommand`, `downloadUrl`,
  `powershellScript` can never slip through; the Agent names such fields explicitly as *forbidden*.
  Trade-off: adding a field requires a new `schemaVersion` (e.g. `1.1`) that the Agent explicitly supports.
* `occupations` and `tier` are **optional** (the spec example has them, but Custom Setup has neither).
* Unknown `appId`s are **schema-valid**: an older Agent receiving a newer profile skips them with a reason
  instead of rejecting the whole profile.
* The Agent additionally rejects JSON with duplicate keys, comments, depth > 16 or size > 1 MiB.
  (Browsers' `JSON.parse` silently keeps the last duplicate key; the Web never produces such files.)

## Catalog
`apps/web/data/software-catalog.json`, validated by `packages/profile-schema/catalog.schema.json`.
The catalog is compiled **into** the Agent (embedded resource) — the Agent never downloads install
instructions at runtime. Only `install.method = "winget"` with a regex-checked `packageId` can be installed.
