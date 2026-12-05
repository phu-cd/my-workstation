# My Workstation — Set up once. Work anywhere.

Monorepo for Milestone 0 + 1 (spec: `docs/SYSTEM_SPEC.md`).

```
apps/web                 Next.js 16 static site (no account, profiles in localStorage) → Cloudflare static assets
apps/web/data            software-catalog.json (85 entries, 8 installable by the Agent)
apps/windows-agent       .NET 10 LTS: Agent.Core / Agent.Installers / Agent.Infrastructure / Agent.App (WinForms) / Agent.Cli
packages/profile-schema  Profile Schema 1.0 + catalog schema + shared validator + valid/invalid fixtures
scripts/publish-agent.sh Builds win-x64 zips and stages the download for the website
docs/                    spec, schema, security model, how to add apps, M1 test report
```

## Prerequisites
Node 22+ and pnpm (corepack), .NET SDK 10.0.x. (Linux works for everything except running the Windows app.)

## Commands
```bash
pnpm install
pnpm test:schema                 # JSON Schema, fixtures, catalog
pnpm test:web                    # vitest unit tests
pnpm test:agent                  # dotnet test (core logic with mocked winget)
pnpm build:web                   # static export → apps/web/out
pnpm e2e:web                     # Playwright against apps/web/out (set PW_CHROME_PATH to use a system Chrome)
bash scripts/publish-agent.sh    # Agent zips → artifacts/agent, lite zip → apps/web/public/downloads
```

## Deploy to Cloudflare (Workers static assets)
```bash
bash scripts/publish-agent.sh && pnpm build:web
cd apps/web && npx wrangler login && npx wrangler deploy     # config: apps/web/wrangler.jsonc
```
The self-contained Agent zip (~44 MB) exceeds Cloudflare's 25 MiB per-file limit and is published on
[GitHub Release v0.2.0](https://github.com/phu-cd/my-workstation/releases/tag/v0.2.0).

## Agent: one exe, prerequisite phase built in
`MyWorkstation.Agent.exe` (standalone zip — recommended) first runs **Step 1/2 "Chuẩn bị WinGet"**: it checks WinGet/App
Installer and, if missing, downloads the official Microsoft packages from `github.com/microsoft/winget-cli`, verifies SHA-256
and the Microsoft Authenticode signature, installs them for the current user and verifies `winget --version`. Only then the
profile/licence/install flow unlocks. See [docs/PREREQUISITES.md](docs/PREREQUISITES.md).
```
MyWorkstation.Agent.exe --check                      # only check WinGet (exit 0 ready, 10 needs install, 3 blocked)
MyWorkstation.Agent.exe --install-prereqs --quiet    # check + install WinGet if missing
```

## Agent CLI (Windows)
```
mw-agent prereqs [--check] [--quiet]
mw-agent validate profile.json
mw-agent plan profile.json
mw-agent run profile.json --yes --accept-package-agreements
mw-agent resume --yes
```

## Live deployment
- Website: https://my-workstation.phuc97222.workers.dev — Worker `my-workstation` (static assets) on the owner's Cloudflare account.
- Source: https://github.com/phu-cd/my-workstation (public, branch `master`).
- Agent **standalone** (~44 MB, recommended, one exe, no .NET needed): [Release v0.2.0](https://github.com/phu-cd/my-workstation/releases/tag/v0.2.0). The secondary **lite** zip (0.3 MB, needs the .NET 10 Desktop Runtime) is served from `/downloads/` on the Worker.
- Redeploy with your own login: `bash scripts/publish-agent.sh   # STANDALONE_URL defaults to the v$VERSION GitHub Release asset && pnpm build:web && cd apps/web && npx wrangler deploy`.
- Connector-based upload helper: `scripts/cf-assets-manifest.mjs` (BLAKE3 of base64+ext, first 32 hex).

## Cảnh báo tồn đọng
Xem [docs/WARNINGS.md](docs/WARNINGS.md).
