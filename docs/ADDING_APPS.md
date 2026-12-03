# Adding an app to the catalog

1. Add an entry in `scripts/generate-catalog.mjs` and regenerate `apps/web/data/software-catalog.json` (`node scripts/generate-catalog.mjs apps/web/data/software-catalog.json`; shape: `packages/profile-schema/catalog.schema.json`).
   * `appId`: lowercase, stable forever (never rename; deprecate with `metadata.status: "deprecated"`).
   * `license.type`: `free | open_source | freemium | paid | trial` — do not guess; check the publisher.
   * Never put prices; use `license.notes` ("Kiểm tra tại nhà phát hành").
2. For WinGet: verify the id exists in https://github.com/microsoft/winget-pkgs (`manifests/<letter>/<Publisher>/<Name>`)
   and check the installer scope/elevation in the latest `*.installer.yaml`.
3. Keep `install.supportedByAgent: false` until the adapter has been tested on a **clean** Windows 10 and 11 VM.
   Then set `supportedByAgent: true`, `testStatus: "verified_clean_windows"`, `metadata.verifiedAt`.
4. Run `pnpm test:schema && pnpm test:web && pnpm test:agent`. The Agent embeds the catalog at build time,
   so a new Agent build is needed for it to install new apps.
