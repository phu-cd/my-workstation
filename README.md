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
The self-contained Agent zip (~44 MB) exceeds Cloudflare's 25 MiB per-file limit; host it on GitHub Releases or R2
and re-run `STANDALONE_URL=https://… bash scripts/publish-agent.sh` so the download page links to it.

## Agent CLI (Windows)
```
mw-agent validate profile.json
mw-agent plan profile.json
mw-agent run profile.json --yes --accept-package-agreements
mw-agent resume --yes
```

## Live deployment
https://my-workstation.phuc97222.workers.dev — Worker `my-workstation` (static assets) on the owner's Cloudflare account, deployed 2026-12-03
through the Cloudflare MCP connector (assets-upload-session → assets/upload → script PUT with `assets.jwt` + `_headers` config → workers.dev enabled),
without API tokens. Only the lite Agent zip (0.3 MB) is served; the 44 MB standalone zip is not deployed.
Normal redeploy with your own login: `cd apps/web && npx wrangler deploy`.
`scripts/cf-assets-manifest.mjs` is the helper used to hash assets (BLAKE3 of base64+ext, first 32 hex) for the connector-based upload.

## Cảnh báo tồn đọng
Xem [docs/WARNINGS.md](docs/WARNINGS.md).
