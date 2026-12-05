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
[GitHub Release v0.1.0](https://github.com/phu-cd/my-workstation/releases/tag/v0.1.0).

## Agent CLI (Windows)
```
mw-agent validate profile.json
mw-agent plan profile.json
mw-agent run profile.json --yes --accept-package-agreements
mw-agent resume --yes
```

## Live deployment
- Website: https://my-workstation.phuc97222.workers.dev — Worker `my-workstation` (static assets) on the owner's Cloudflare account.
- Source: https://github.com/phu-cd/my-workstation (public, branch `master`).
- Agent standalone (~44 MB): [Release v0.1.0](https://github.com/phu-cd/my-workstation/releases/tag/v0.1.0). The lite zip (0.3 MB) is also served from `/downloads/` on the Worker.
- Redeploy with your own login: `STANDALONE_URL=https://github.com/phu-cd/my-workstation/releases/download/v0.1.0/MyWorkstation-Agent-0.1.0-win-x64-standalone.zip bash scripts/publish-agent.sh && pnpm build:web && cd apps/web && npx wrangler deploy`.
- Connector-based upload helper: `scripts/cf-assets-manifest.mjs` (BLAKE3 of base64+ext, first 32 hex).

## Cảnh báo tồn đọng
Xem [docs/WARNINGS.md](docs/WARNINGS.md).
